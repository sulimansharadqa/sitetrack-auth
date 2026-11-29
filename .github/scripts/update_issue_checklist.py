#!/usr/bin/env python3
"""Update unchecked checklist items on linked open GitHub issues.

Reads `completed_tasks` from the structured PR review output, additively flips
matching `- [ ]` / `* [ ]` checkboxes to `- [x]` on open linked issues only,
and optionally reports remaining unchecked tasks on open closing (`closes`) issues.
"""

from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
from collections import defaultdict
from pathlib import Path

CHECKBOX_RE = re.compile(r"^(\s*[-*]\s+)\[ \](\s+.*)$")
FENCE_RE = re.compile(r"^\s*(```|~~~)")
HEADING_RE = re.compile(r"^(#{1,6})\s+(.+?)\s*$")
CHECKLIST_HEADING_RE = re.compile(r"^(?:task\s+checklist|tasks|checklist)$", re.I)
PREFIX_STRIP_RE = re.compile(r"^[-*]\s*\[\s*[xX ]?\s*\]\s*")
WS_RE = re.compile(r"\s+")
STOPWORDS = frozenset({"a", "an", "and", "as", "at", "by", "for", "from", "in", "into", "of", "on", "or", "the", "to", "with"})


def normalize_task(text: str) -> str:
    """Normalize checklist text for resilient matching without mutating source lines."""
    cleaned = PREFIX_STRIP_RE.sub("", text.strip())
    cleaned = cleaned.replace("`", "")
    cleaned = cleaned.replace("\u2014", "-").replace("\u2013", "-")
    cleaned = WS_RE.sub(" ", cleaned).strip().casefold()
    return cleaned


def normalize_alnum(text: str) -> str:
    """Normalize punctuation and symbols (e.g., '&' -> 'and') for symbol-tolerant matching."""
    cleaned = normalize_task(text).replace("&", " and ")
    return " ".join(re.findall(r"[a-z0-9]+", cleaned))


def run_gh_api(args: list[str], stdin_data: str | None = None) -> str:
    """Invoke `gh api` and return stdout, raising RuntimeError on failure."""
    res = subprocess.run(
        ["gh", "api", *args],
        input=stdin_data,
        text=True,
        capture_output=True,
        encoding="utf-8",
    )
    if res.returncode != 0:
        raise RuntimeError(f"gh api {' '.join(args)} failed: {res.stderr.strip()}")
    return res.stdout


def content_tokens(norm_text: str) -> set[str]:
    """Return meaningful lowercase tokens for resilient overlap matching."""
    return {t for t in re.findall(r"[a-z0-9]+", norm_text) if len(t) >= 2 and t not in STOPWORDS}


def extract_unchecked_items(lines: list[str]) -> list[tuple[int, str, str, str]]:
    """Return `(line_idx, prefix, rest, normalized)` for `- [ ]` lines outside code fences.

    When an issue contains an explicit `Task Checklist` / `Tasks` / `Checklist` heading,
    limit matching and remaining-task checks to that section so informational `- [ ]` lines
    elsewhere in the body cannot accidentally block closing PRs.
    """
    all_unchecked: list[tuple[int, str, str, str]] = []
    scoped_unchecked: list[tuple[int, str, str, str]] = []
    has_checklist_heading = False
    in_checklist_section = False
    section_level = 0
    in_fence = False
    fence_char = ""

    for idx, line in enumerate(lines):
        fm = FENCE_RE.match(line)
        if fm:
            marker = fm.group(1)
            if not in_fence:
                in_fence = True
                fence_char = marker[0]
            elif marker[0] == fence_char:
                in_fence = False
                fence_char = ""
            continue
        if in_fence:
            continue

        hm = HEADING_RE.match(line)
        if hm:
            lvl = len(hm.group(1))
            title = hm.group(2).strip()
            if CHECKLIST_HEADING_RE.match(title):
                has_checklist_heading = True
                in_checklist_section = True
                section_level = lvl
            elif in_checklist_section and lvl <= section_level:
                in_checklist_section = False
            continue

        m = CHECKBOX_RE.match(line)
        if m:
            entry = (idx, m.group(1), m.group(2), normalize_task(m.group(2)))
            all_unchecked.append(entry)
            if in_checklist_section:
                scoped_unchecked.append(entry)

    return scoped_unchecked if has_checklist_heading else all_unchecked


def find_completed_lines(body: str, targets: list[str]) -> tuple[str, list[str]]:
    """Return updated issue body and list of newly ticked checklist texts."""
    norm_targets = [normalize_task(t) for t in targets if normalize_task(t)]
    if not norm_targets or not body:
        return body, []

    newline = "\r\n" if "\r\n" in body else "\n"
    trailing_nl = body.endswith("\n")
    lines = body.splitlines()
    unchecked = extract_unchecked_items(lines)

    matched_indices: set[int] = set()
    for idx, _prefix, _rest, line_norm in unchecked:
        if line_norm in norm_targets:
            matched_indices.add(idx)

    # Symbol-tolerant exact match (handles '&' vs 'and', '/', trailing periods, etc.)
    alnum_targets = {normalize_alnum(t) for t in targets if normalize_alnum(t)}
    for idx, _prefix, rest, _line_norm in unchecked:
        if idx not in matched_indices and normalize_alnum(rest) in alnum_targets:
            matched_indices.add(idx)

    # Secondary unique substring match for shortened summaries (>= 18 chars)
    for target in norm_targets:
        if len(target) < 18:
            continue
        if any(line_norm == target for idx, _, _, line_norm in unchecked if idx in matched_indices):
            continue
        candidates = [
            idx
            for idx, _, _, line_norm in unchecked
            if idx not in matched_indices and (target in line_norm or line_norm in target)
        ]
        if len(candidates) == 1:
            matched_indices.add(candidates[0])

    # Tertiary unique keyword-overlap fallback for minor AI rephrasings
    for target in norm_targets:
        target_alnum = normalize_alnum(target)
        if any(
            line_norm == target
            or normalize_alnum(rest) == target_alnum
            or (len(target) >= 18 and (target in line_norm or line_norm in target))
            for idx, _, rest, line_norm in unchecked
            if idx in matched_indices
        ):
            continue
        t_toks = content_tokens(target)
        if not t_toks:
            continue
        # Unique exact token-set match handles short 1-2 word items like "`IEmailService` & `MailKitEmailService`"
        exact_tok_candidates = [
            idx
            for idx, _prefix, _rest, line_norm in unchecked
            if idx not in matched_indices and content_tokens(line_norm) == t_toks
        ]
        if len(exact_tok_candidates) == 1:
            matched_indices.add(exact_tok_candidates[0])
            continue
        if len(t_toks) < 3:
            continue
        scored: list[tuple[float, float, int]] = []
        for idx, _prefix, _rest, line_norm in unchecked:
            if idx in matched_indices:
                continue
            l_toks = content_tokens(line_norm)
            if not l_toks:
                continue
            inter = len(t_toks & l_toks)
            if inter < 3:
                continue
            jaccard = inter / len(t_toks | l_toks)
            recall = inter / len(t_toks)
            if jaccard >= 0.65 and recall >= 0.75:
                scored.append((jaccard, recall, idx))
        if scored:
            scored.sort(reverse=True)
            best_score, _best_rec, best_idx = scored[0]
            runner_up = scored[1][0] if len(scored) > 1 else 0.0
            if (best_score - runner_up) >= 0.15:
                matched_indices.add(best_idx)

    if not matched_indices:
        return body, []

    ticked_texts: list[str] = []
    for idx, prefix, rest, _ in unchecked:
        if idx in matched_indices:
            lines[idx] = f"{prefix}[x]{rest}"
            ticked_texts.append(rest.strip())

    updated = newline.join(lines)
    if trailing_nl:
        updated += newline
    return updated, ticked_texts


def match_completed_lines(body: str, targets: list[str]) -> tuple[str, int]:
    """Return updated issue body and count of newly ticked `- [ ]` lines."""
    updated, ticked_texts = find_completed_lines(body, targets)
    return updated, len(ticked_texts)


def find_remaining_unchecked(body: str) -> list[str]:
    """Return all remaining unchecked checklist item texts outside code fences."""
    if not body:
        return []
    return [rest.strip() for _idx, _prefix, rest, _norm in extract_unchecked_items(body.splitlines())]


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--review-json", required=True)
    parser.add_argument("--linked-issues", required=True)
    parser.add_argument("--repo", required=True)
    parser.add_argument("--summary-out", required=False, default="")
    parser.add_argument("--unclosed-out", required=False, default="")
    parser.add_argument("--refs-completed-out", required=False, default="")
    args = parser.parse_args()

    if args.summary_out:
        Path(args.summary_out).write_text("", encoding="utf-8", newline="\n")
    if args.unclosed_out:
        Path(args.unclosed_out).write_text("[]\n", encoding="utf-8", newline="\n")
    if args.refs_completed_out:
        Path(args.refs_completed_out).write_text("[]\n", encoding="utf-8", newline="\n")

    review_data = json.loads(Path(args.review_json).read_text(encoding="utf-8"))
    linked_data = json.loads(Path(args.linked_issues).read_text(encoding="utf-8"))

    allowed_open: dict[int, str] = {}
    closes_open: set[int] = set()
    for item in linked_data:
        if str(item.get("state", "")).upper() != "OPEN" or item.get("number") is None:
            continue
        num = int(item["number"])
        mode = str(item.get("mode", "closes")).lower()
        allowed_open[num] = str(item.get("title") or "")
        if mode == "closes":
            closes_open.add(num)

    if not allowed_open:
        return 0

    tasks_by_issue: dict[int, list[str]] = defaultdict(list)
    for entry in review_data.get("completed_tasks") or []:
        if not isinstance(entry, dict):
            continue
        raw_num = entry.get("issue_number")
        task_text = entry.get("task_text")
        if not isinstance(task_text, str) or not task_text.strip():
            continue
        try:
            issue_num = int(raw_num)
        except (TypeError, ValueError):
            continue
        if issue_num in allowed_open:
            tasks_by_issue[issue_num].append(task_text)

    issues_to_inspect = sorted(set(tasks_by_issue.keys()) | (closes_open if args.unclosed_out else set()))
    if not issues_to_inspect:
        return 0

    summary_sections: list[str] = []
    unclosed_sections: list[dict] = []
    refs_completed_sections: list[dict] = []
    owner, repo = args.repo.split("/", 1)

    for issue_num in issues_to_inspect:
        live = json.loads(run_gh_api([f"repos/{owner}/{repo}/issues/{issue_num}"]))
        if live.get("pull_request") is not None or str(live.get("state", "")).lower() != "open":
            continue

        body = live.get("body") or ""
        effective_body = body
        targets = tasks_by_issue.get(issue_num, [])

        if targets:
            updated_body, ticked_texts = find_completed_lines(body, targets)
            if ticked_texts:
                payload = json.dumps({"body": updated_body})
                run_gh_api(
                    [f"repos/{owner}/{repo}/issues/{issue_num}", "-X", "PATCH", "--input", "-"],
                    stdin_data=payload,
                )
                effective_body = updated_body
                print(f"Issue #{issue_num}: ticked {len(ticked_texts)} completed checklist item(s).")
                items_md = "\n".join(
                    f"  - {t[:97]}..." if len(t) > 100 else f"  - {t}"
                    for t in ticked_texts[:6]
                )
                if len(ticked_texts) > 6:
                    items_md += f"\n  - ...and {len(ticked_texts) - 6} more"
                summary_sections.append(f"- **Issue #{issue_num}:** auto-ticked {len(ticked_texts)} task(s)\n{items_md}")
            else:
                print(f"Issue #{issue_num}: 0 new checklist items matched.")

        if args.unclosed_out and issue_num in closes_open:
            remaining = find_remaining_unchecked(effective_body)
            if remaining:
                print(f"Issue #{issue_num}: {len(remaining)} unchecked checklist item(s) still remaining.")
                unclosed_sections.append({
                    "issue_number": issue_num,
                    "title": str(live.get("title") or allowed_open.get(issue_num, "")),
                    "remaining_tasks": remaining,
                })
        elif args.refs_completed_out and issue_num not in closes_open:
            remaining = find_remaining_unchecked(effective_body)
            if not remaining and targets:
                refs_completed_sections.append({
                    "issue_number": issue_num,
                    "title": str(live.get("title") or allowed_open.get(issue_num, "")),
                })

    if args.summary_out and (summary_sections or refs_completed_sections):
        parts: list[str] = []
        if summary_sections:
            parts.append("#### Issue Checklist Updated\n" + "\n".join(summary_sections) + "\n")
        if refs_completed_sections:
            notices = "\n".join(
                f"- **Issue #{r['issue_number']}** (`{r['title']}`): all checklist tasks are now `- [x]`, but this PR used `Refs #{r['issue_number']}` so the issue stays **OPEN** in **In Progress**. Close `#{r['issue_number']}` on GitHub if all dependent teammate work is finished."
                for r in refs_completed_sections
            )
            parts.append("#### All Tasks Checked on Open Partial Issue\n" + notices + "\n")
        Path(args.summary_out).write_text("\n".join(parts), encoding="utf-8", newline="\n")

    if args.unclosed_out:
        Path(args.unclosed_out).write_text(
            json.dumps(unclosed_sections, indent=2) + "\n",
            encoding="utf-8",
            newline="\n",
        )
    if args.refs_completed_out:
        Path(args.refs_completed_out).write_text(
            json.dumps(refs_completed_sections, indent=2) + "\n",
            encoding="utf-8",
            newline="\n",
        )

    return 0


if __name__ == "__main__":
    sys.exit(main())
