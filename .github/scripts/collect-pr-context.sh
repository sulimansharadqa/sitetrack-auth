#!/usr/bin/env bash
set -euo pipefail

# Collects PR metadata, full linked GitHub Issue details (both Closes and Refs),
# runs deterministic pre-AI issue linkage checks, and builds targeted repo context
# to avoid false positives on pre-existing code without exceeding free-tier tokens.

PR_NUMBER=""
OUT_DIR=""
MAX_CONTEXT_BYTES=28000
MAX_FILE_BYTES=4500

while [ "$#" -gt 0 ]; do
  case "$1" in
    --pr) PR_NUMBER="$2"; shift 2 ;;
    --out-dir) OUT_DIR="$2"; shift 2 ;;
    *) echo "Unknown argument: $1" >&2; exit 2 ;;
  esac
done

if [ -z "$PR_NUMBER" ] || [ -z "$OUT_DIR" ]; then
  echo "Usage: collect-pr-context.sh --pr <number> --out-dir <dir>" >&2
  exit 2
fi

if [ -z "${GITHUB_REPOSITORY:-}" ]; then
  echo "Error: GITHUB_REPOSITORY is required." >&2
  exit 2
fi

REPO_OWNER="${GITHUB_REPOSITORY%%/*}"
REPO_NAME="${GITHUB_REPOSITORY#*/}"

mkdir -p "$OUT_DIR"

# 1) Fetch PR metadata, comments & diff
gh pr view "$PR_NUMBER" \
  --repo "$GITHUB_REPOSITORY" \
  --json number,title,body,author,baseRefName,headRefName,labels,commits,files,closingIssuesReferences,comments,mergeable \
  > "$OUT_DIR/pr_meta.json"

if ! gh pr diff "$PR_NUMBER" --repo "$GITHUB_REPOSITORY" > "$OUT_DIR/pr.diff" 2>/dev/null; then
  git diff "origin/${GITHUB_BASE_REF:-dev}...HEAD" > "$OUT_DIR/pr.diff" 2>/dev/null || : > "$OUT_DIR/pr.diff"
fi

if gh api --paginate "repos/${REPO_OWNER}/${REPO_NAME}/pulls/${PR_NUMBER}/files" \
  --jq '.[] | "\(.filename)\t\(.additions // 0)\t\(.deletions // 0)"' \
  > "$OUT_DIR/pr_files_tsv.tmp" 2>/dev/null && [ -s "$OUT_DIR/pr_files_tsv.tmp" ]; then
  cut -f1 "$OUT_DIR/pr_files_tsv.tmp" > "$OUT_DIR/changed_files.txt"
  awk -F'\t' '{ printf "- %s (+%s/-%s)\n", $1, $2, $3 }' "$OUT_DIR/pr_files_tsv.tmp" > "$OUT_DIR/pr_diff_stat.txt"
else
  jq -r '.files[]?.path // empty' "$OUT_DIR/pr_meta.json" > "$OUT_DIR/changed_files.txt" 2>/dev/null || : > "$OUT_DIR/changed_files.txt"
  jq -r '.files[]? | "- \(.path) (+\(.additions // 0)/-\(.deletions // 0))"' \
    "$OUT_DIR/pr_meta.json" > "$OUT_DIR/pr_diff_stat.txt" 2>/dev/null || : > "$OUT_DIR/pr_diff_stat.txt"
fi
rm -f "$OUT_DIR/pr_files_tsv.tmp"

python3 - "$OUT_DIR/pr.diff" "$OUT_DIR/pr_filtered.diff" <<'PY'
import re
import sys
from pathlib import Path

raw_diff = Path(sys.argv[1]).read_text(encoding="utf-8", errors="replace")
out_path = Path(sys.argv[2])

IGNORED_EXACT = {
    "package-lock.json",
    "pnpm-lock.yaml",
    "yarn.lock",
    "bun.lock",
    "bun.lockb",
    "npm-shrinkwrap.json",
}

def is_ignored_path(path: str) -> str | None:
    name = path.rsplit("/", 1)[-1]
    lower = path.lower()
    lower_name = name.lower()
    if lower_name in IGNORED_EXACT:
        return "lockfile"
    if lower_name.endswith(".designer.cs"):
        return "designer file"
    if lower_name.endswith("modelsnapshot.cs"):
        return "EF Core model snapshot"
    if lower_name.endswith((".svg", ".min.js", ".min.css", ".map")):
        return "generated asset"
    return None

def is_migration_code(path: str) -> bool:
    return bool(re.search(r"(^|/)migrations/[^/]+\.cs$", path, re.IGNORECASE))

chunks = re.split(r"(?m)^(?=diff --git )", raw_diff)
primary_chunks = []
migration_chunks = []
omitted = []

for chunk in chunks:
    if not chunk.strip():
        continue
    m = re.match(r"^diff --git a/(.*?) b/(.*?)(?:\r?\n|$)", chunk)
    path = m.group(2) if m else ""
    if path.startswith('"') and path.endswith('"'):
        path = path[1:-1]

    reason = is_ignored_path(path) if path else None
    if reason is None and ("\nGIT binary patch" in chunk or "\nBinary files " in chunk):
        reason = "binary diff"

    if reason is not None:
        omitted.append(f"- {path or '<unknown>'} ({reason})")
        continue

    if path and is_migration_code(path):
        migration_chunks.append(chunk)
    else:
        primary_chunks.append(chunk)

parts = []
if omitted:
    parts.append("=== OMITTED GENERATED / LOCKFILE / BINARY DIFFS (still counted in PR) ===\n" + "\n".join(omitted) + "\n")

kept = primary_chunks + migration_chunks
if kept:
    parts.append("\n".join(c.rstrip("\r\n") for c in kept) + "\n")
else:
    parts.append("*(All diff hunks were omitted because only lockfiles, snapshots/designers, assets, or binaries changed.)*\n")

out_path.write_text("\n".join(parts), encoding="utf-8", newline="\n")
PY

PR_BODY=$(jq -r '.body // empty' "$OUT_DIR/pr_meta.json")
CHANGED_FILES=$(cat "$OUT_DIR/changed_files.txt" 2>/dev/null || true)

# Extract recent non-bot PR comments (capped to latest 10 comments / 6000 bytes)
jq -r '
  [.comments[]? | select((.author.login // "") | test("\\[bot\\]$") | not)]
  | .[-10:]
  | .[]
  | "[\(.createdAt // "")] @\(.author.login // "unknown") (\(.authorAssociation // "NONE")):\n\(.body // "")\n---"
' "$OUT_DIR/pr_meta.json" > "$OUT_DIR/pr_comments_all.txt" 2>/dev/null || : > "$OUT_DIR/pr_comments_all.txt"
head -c 6000 "$OUT_DIR/pr_comments_all.txt" > "$OUT_DIR/pr_comments.txt"
rm -f "$OUT_DIR/pr_comments_all.txt"

PR_COMMENTS_TEXT=$(cat "$OUT_DIR/pr_comments.txt" 2>/dev/null || true)

# 2) Resolve linked issues with mode ("closes" vs "refs")
SEEN_ISSUES="|"
CLOSING_SET="|"
CONFLICTING_LINK_ISSUES=""
ISSUE_ENTRIES=()

add_issue_entry() {
  local num="${1//$'\r'/}"
  local mode="$2"
  [[ "$num" =~ ^[0-9]+$ ]] || return 0
  case "$SEEN_ISSUES" in
    *"|$num|"*) return 0 ;;
  esac

  local issue_json
  issue_json=$(gh api "repos/${REPO_OWNER}/${REPO_NAME}/issues/${num}" 2>/dev/null || true)
  [ -z "$issue_json" ] && return 0

  # Skip if the number actually refers to a Pull Request rather than an Issue
  if printf '%s' "$issue_json" | jq -e '.pull_request != null' >/dev/null 2>&1; then
    return 0
  fi

  local formatted
  formatted=$(printf '%s' "$issue_json" | jq -c --arg mode "$mode" '{
    number: .number,
    mode: $mode,
    state: (.state | ascii_upcase),
    title: .title,
    labels: [.labels[]?.name],
    url: .html_url,
    body: (.body // "")
  }')

  SEEN_ISSUES="${SEEN_ISSUES}${num}|"
  [ "$mode" = "closes" ] && CLOSING_SET="${CLOSING_SET}${num}|"
  ISSUE_ENTRIES+=("$formatted")
}

# Authoritative GitHub closingIssuesReferences -> mode: "closes"
while IFS= read -r num; do
  if [ -n "$num" ]; then
    add_issue_entry "$num" "closes"
  fi
done < <(jq -r '.closingIssuesReferences[]?.number' "$OUT_DIR/pr_meta.json" 2>/dev/null || true)

# Partial references in PR body (Refs #12, Related to #12, Part of #12) -> mode: "refs"
# Strip HTML template comments, fenced code blocks, and inline backticks so examples don't falsely link
strip_markdown_noise() {
  python3 -c 'import re,sys; t=sys.stdin.read(); t=re.sub(r"<!--.*?-->","",t,flags=re.S); t=re.sub(r"(?m)^[ \t]*(```|~~~)[^\n]*\n.*?^[ \t]*\1[^\n]*","",t,flags=re.S); t=re.sub(r"`+[^`\n]*`+","",t); sys.stdout.write(t)' 2>/dev/null || cat
}

PR_BODY_STRIPPED=$(printf '%s' "$PR_BODY" | strip_markdown_noise)
PR_COMMENTS_STRIPPED=$(printf '%s' "${PR_COMMENTS_TEXT:-}" | strip_markdown_noise)
while IFS= read -r num; do
  [ -z "$num" ] && continue
  case "$CLOSING_SET" in
    *"|$num|"*)
      case "|${CONFLICTING_LINK_ISSUES}|" in
        *"|$num|"*) ;;
        *) CONFLICTING_LINK_ISSUES="${CONFLICTING_LINK_ISSUES:+${CONFLICTING_LINK_ISSUES}, }#${num}" ;;
      esac
      continue
      ;;
  esac
  add_issue_entry "$num" "refs"
done < <(printf '%s\n' "$PR_BODY_STRIPPED" \
  | grep -oiE '(refs?|related[[:space:]]+to|part[[:space:]]+of)[[:space:]:]+#[0-9]+' \
  | grep -oE '[0-9]+' || true)

# If no issue was linked in PR body, only accept explicit linking directives in non-bot PR comments
if [ "${#ISSUE_ENTRIES[@]}" -eq 0 ] && [ -n "${PR_COMMENTS_STRIPPED:-}" ]; then
  while IFS= read -r num; do
    [ -n "$num" ] && add_issue_entry "$num" "refs"
  done < <(printf '%s\n' "$PR_COMMENTS_STRIPPED" \
    | grep -oiE '(close[sd]?|fix(e[sd])?|resolve[sd]?|refs?|related[[:space:]]+to|part[[:space:]]+of)[[:space:]:]+#[0-9]+' \
    | grep -oE '[0-9]+' || true)
fi

if [ "${#ISSUE_ENTRIES[@]}" -gt 0 ]; then
  printf '%s\n' "${ISSUE_ENTRIES[@]}" | jq -s '.' > "$OUT_DIR/linked_issues_detail.json"
else
  printf '[]\n' > "$OUT_DIR/linked_issues_detail.json"
fi

# 3) Deterministic Pre-AI Checks (Build Artifacts, Secrets, Base Branch Guard, Merge Conflicts, Linked Issues)
PRECHECK_FAILED=0
IS_RELEASE_PR=0
UNAUTHORIZED_MAIN=0
rm -f "$OUT_DIR/precheck_reject.md" "$OUT_DIR/artifact_files.tmp"
printf '0\n' > "$OUT_DIR/is_release_pr.flag"
printf '0\n' > "$OUT_DIR/unauthorized_main.flag"

DELETED_FILES=$(git diff --name-only --diff-filter=D "origin/${GITHUB_BASE_REF:-dev}...HEAD" 2>/dev/null || true)
printf '%s\n' "$CHANGED_FILES" | tr -d '\r' \
  | grep -E '(^|/)(bin|obj|node_modules|\.angular|dist|\.vs|wwwroot/uploads)(/|$)' \
  | while IFS= read -r af; do
      [ -z "$af" ] && continue
      case "${af##*/}" in
        .gitkeep|.gitignore) continue ;;
      esac
      if [ -n "$DELETED_FILES" ] && printf '%s\n' "$DELETED_FILES" | grep -qxF "$af"; then
        continue
      fi
      printf '%s\n' "$af"
    done > "$OUT_DIR/artifact_files.tmp" || true

if [ -s "$OUT_DIR/artifact_files.tmp" ]; then
  PRECHECK_FAILED=1
  ARTIFACT_COUNT=$(wc -l < "$OUT_DIR/artifact_files.tmp" | tr -d '[:space:]')
  ARTIFACT_LIST=$(head -n 15 "$OUT_DIR/artifact_files.tmp" | sed 's/^/     - `/' | sed 's/$/`/')
  if [ "$ARTIFACT_COUNT" -gt 15 ]; then
    ARTIFACT_LIST="${ARTIFACT_LIST}"$'\n'"     - ...and $((ARTIFACT_COUNT - 15)) more"
  fi
  ARTIFACT_DIRS=$(awk -F/ '{
    out=""
    for (i=1; i<=NF; i++) {
      out = (i==1 ? $i : out "/" $i)
      if ($i ~ /^(bin|obj|node_modules|\.angular|dist|\.vs)$/) {
        print out
        break
      }
      if (i > 1 && $(i-1) == "wwwroot" && $i == "uploads") {
        print out
        break
      }
    }
  }' "$OUT_DIR/artifact_files.tmp" | sort -u)
  RM_CMD="git rm -r --cached"
  while IFS= read -r dir; do
    [ -n "$dir" ] && RM_CMD="$RM_CMD \"$dir\""
  done <<< "$ARTIFACT_DIRS"

  cat <<EOF > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** Pre-review guardrail (Build Artifacts)

This pull request includes generated build, dependency, or local upload artifacts that must not be tracked in Git.

#### Issue Alignment
- **Linked Issue:** Not evaluated (remove committed build artifacts first)
- **Requirements / Tasks Match:** Blocked by committed build/dependency/upload artifacts.
- **Scope Check:** Contains generated or upload output folders

#### Blocking Issues
1. **[Section 2.3] Committed Build / Dependency / Upload Artifacts**
   - **Location:**
${ARTIFACT_LIST}
   - **Violation:** Generated or local test-upload folders (\`bin/\`, \`obj/\`, \`node_modules/\`, \`.angular/\`, \`dist/\`, \`.vs/\`, \`wwwroot/uploads/\`) must not be committed to the repository.
   - **Required Fix:** Untrack these folders from Git (this keeps them on your computer) and push the commit:
     \`\`\`bash
     ${RM_CMD}
     git commit -m "chore: remove committed build artifacts"
     git push
     \`\`\`
EOF
fi
rm -f "$OUT_DIR/artifact_files.tmp"

if [ "$PRECHECK_FAILED" -eq 0 ]; then
  # Deterministic secrets & forbidden dotfiles precheck across changed files and commit history
  BASE_REF=$(jq -r '.baseRefName // "dev"' "$OUT_DIR/pr_meta.json")
  python3 - "$OUT_DIR/changed_files.txt" "$OUT_DIR/pr.diff" "$OUT_DIR/secret_items.md" "$OUT_DIR/secret_meta.env" "${BASE_REF}" <<'PY'
import re, subprocess, sys
from pathlib import Path

changed = [ln.strip() for ln in Path(sys.argv[1]).read_text(encoding="utf-8", errors="replace").splitlines() if ln.strip()]
pr_diff = Path(sys.argv[2]).read_text(encoding="utf-8", errors="replace")
items_out = Path(sys.argv[3])
env_out = Path(sys.argv[4])
base_ref = sys.argv[5] or "main"

deleted = set()
try:
    d_res = subprocess.run(["git", "diff", "--name-only", "--diff-filter=D", f"origin/{base_ref}...HEAD"], capture_output=True, text=True)
    if d_res.returncode == 0:
        deleted = {ln.strip() for ln in d_res.stdout.splitlines() if ln.strip()}
except Exception:
    pass

SAFE_ENV_NAMES = {".env.example", ".env.sample", ".env.template", ".env.dist"}
FORBIDDEN_FILE_RE = re.compile(r"(^|/)\.env(\.[^/]+)?$|(^|/)appsettings(\.[^/]+)?\.local\.json$|(^|/)appsettings\.Local\.json$|\.secrets\.json$", re.I)

forbidden_files = []
for f in changed:
    if f in deleted:
        continue
    name = f.rsplit("/", 1)[-1].lower()
    if name in SAFE_ENV_NAMES:
        continue
    if FORBIDDEN_FILE_RE.search(f):
        forbidden_files.append(f)

KEY_RE = re.compile(r"(AIza[0-9A-Za-z_-]{20,}|sk-or-v1-[0-9a-f]{20,}|ghp_[0-9A-Za-z]{20,}|github_pat_[0-9A-Za-z_]{20,}|-----BEGIN [A-Z ]*PRIVATE KEY-----)")
APPSET_RE = re.compile(r'''"(Key|Password|DefaultPassword)"\s*:\s*"([^"]+)"|Password=([^";\s]+)''', re.I)
PLACEHOLDER_RE = re.compile(r"^(CHANGE_ME.*|YOUR_.*|REPLACE_.*|PLACEHOLDER.*|DUMMY.*|<.*>|\$\{.*\}|\*+|dev|test|example)$", re.I)

def should_skip_path_for_content(p: str) -> bool:
    low = p.lower()
    return (
        low.startswith((".github/", ".githooks/"))
        or low.endswith((".example.json", ".md"))
        or low.rsplit("/", 1)[-1] in SAFE_ENV_NAMES
    )

def scan_diff_text(text: str, source_label: str) -> list[str]:
    hits = []
    cur_file = ""
    for line in text.splitlines():
        if line.startswith("diff --git "):
            m = re.match(r"^diff --git a/(.*?) b/(.*?)(?:\r?\n|$)", line)
            cur_file = m.group(2).strip('"') if m else ""
            continue
        if not line.startswith("+") or line.startswith("+++"):
            continue
        if cur_file and should_skip_path_for_content(cur_file):
            continue
        added = line[1:]
        if KEY_RE.search(added):
            hits.append(f"{cur_file or '<diff>'} ({source_label}: API key/token/private key pattern)")
            continue
        if cur_file and re.search(r"(^|/)appsettings([^/]*)\.json$", cur_file, re.I):
            am = APPSET_RE.search(added)
            if am:
                val = next((g for g in am.groups()[1:] if g), "")
                if val and not PLACEHOLDER_RE.search(val.strip()):
                    hits.append(f"{cur_file} ({source_label}: hardcoded credential/key in appsettings)")
    return hits

secret_hits = scan_diff_text(pr_diff, "PR diff")
history_hits = []
try:
    rev = subprocess.run(["git", "rev-parse", "--verify", f"origin/{base_ref}"], capture_output=True, text=True)
    if rev.returncode == 0:
        log_res = subprocess.run(
            ["git", "log", "-p", "-U0", "--no-merges", f"origin/{base_ref}..HEAD"],
            capture_output=True, text=True, encoding="utf-8", errors="replace",
        )
        if log_res.returncode == 0 and log_res.stdout:
            history_hits = scan_diff_text(log_res.stdout, "commit history")
except Exception:
    pass

all_hits = list(dict.fromkeys(secret_hits + history_hits))
bullets = [f"     - `{f}` (local env/secret file)" for f in forbidden_files[:10]] + [f"     - `{h}`" for h in all_hits[:10]]
items_out.write_text("\n".join(bullets) + ("\n" if bullets else ""), encoding="utf-8", newline="\n")
sec_bad = len(forbidden_files) + len(all_hits)
hist_only = "true" if (history_hits and not secret_hits and not forbidden_files) else "false"
env_out.write_text(f"SEC_BAD={sec_bad}\nHIST_ONLY={hist_only}\n", encoding="utf-8", newline="\n")
PY

  SEC_BAD=0
  HIST_ONLY="false"
  # shellcheck disable=SC1090
  [ -f "$OUT_DIR/secret_meta.env" ] && source "$OUT_DIR/secret_meta.env"
  if [ "${SEC_BAD:-0}" -gt 0 ]; then
    PRECHECK_FAILED=1
    SEC_ITEMS=$(cat "$OUT_DIR/secret_items.md" 2>/dev/null || true)
    HIST_ADVICE=""
    if [ "$HIST_ONLY" = "true" ]; then
      HIST_ADVICE=" Because the secret was introduced in an earlier commit and removed in a later commit, squash/rewrite your branch history (\`git reset --soft origin/${BASE_REF}\`, commit clean changes, and force-push your feature branch) AND rotate the exposed credential."
    fi
    cat <<EOF > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** Pre-review guardrail (Secrets / Env Files)

This pull request contains forbidden local configuration files or exposed credentials/secrets in the diff or branch commit history.

#### Issue Alignment
- **Linked Issue:** Not evaluated (remove secrets/env files first)
- **Requirements / Tasks Match:** Blocked by Section 2.1 security guardrail.
- **Scope Check:** Contains local secret files or leaked credential patterns

#### Blocking Issues
1. **[Section 2.1] Local Secret / Credential Leak Detected**
   - **Location:**
${SEC_ITEMS}
   - **Violation:** \`.env*\`, \`appsettings*.local.json\`, \`.secrets.json\`, and real API keys/tokens/passwords must never be committed anywhere in PR changes or commit history.
   - **Required Fix:** Remove all secret files/values and use \`dotnet user-secrets\` or ignored \`.local.json\` files instead.${HIST_ADVICE}
EOF
  fi
fi

if [ "$PRECHECK_FAILED" -eq 0 ]; then
  BASE_REF=$(jq -r '.baseRefName // "dev"' "$OUT_DIR/pr_meta.json" | tr -d '\r')
  IFS=$'\t' read -r HEAD_REF_VAL PR_AUTHOR_VAL < <(python3 - "$OUT_DIR/pr_meta.json" <<'PY'
import json, sys
o = json.loads(open(sys.argv[1], encoding="utf-8").read())
sys.stdout.buffer.write(f"{o.get('headRefName') or ''}\t{(o.get('author') or {}).get('login') or ''}\n".encode("utf-8"))
PY
)
  HEAD_REF_VAL="${HEAD_REF_VAL%$'\r'}"
  PR_AUTHOR_VAL="${PR_AUTHOR_VAL%$'\r'}"
  if [ "$BASE_REF" = "main" ]; then
    if [ "$HEAD_REF_VAL" != "dev" ] || [ "$PR_AUTHOR_VAL" != "$REPO_OWNER" ]; then
      PRECHECK_FAILED=1
      UNAUTHORIZED_MAIN=1
      cat <<EOF > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Unauthorized Target Branch \`main\`)
**Issue / Scope:** Pre-review guardrail (\`main\` Release Branch)

Pull requests targeting \`main\` are restricted strictly to \`dev -> main\` release PRs created by the repository owner (\`@${REPO_OWNER}\`).

#### Issue Alignment
- **Linked Issue:** Not evaluated (PRs must target \`dev\`)
- **Requirements / Tasks Match:** Blocked — feature, fix, and docs PRs must target \`dev\`.
- **Scope Check:** Branch \`${HEAD_REF_VAL}\` by \`@${PR_AUTHOR_VAL}\` cannot merge into \`main\`

#### Blocking Issues
1. **[Section 2.2] Direct Pull Requests to \`main\` Are Not Allowed**
   - **Location:** \`PR Metadata (Base Branch)\`
   - **Violation:** Base branch is \`main\`, head branch is \`${HEAD_REF_VAL}\`, author is \`@${PR_AUTHOR_VAL}\`. Only \`dev -> main\` PRs opened by \`@${REPO_OWNER}\` may target \`main\`.
   - **Required Fix:** Close this PR and open a Pull Request targeting **\`dev\`** instead.
EOF
    else
      IS_RELEASE_PR=1
    fi
  elif [ "$BASE_REF" != "dev" ]; then
    PRECHECK_FAILED=1
    cat <<EOF > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** Pre-review guardrail (Target Base Branch)

This pull request targets \`${BASE_REF}\` instead of \`dev\`.

#### Issue Alignment
- **Linked Issue:** Not evaluated (PRs must target \`dev\`)
- **Requirements / Tasks Match:** Blocked because teammate PRs must merge into \`dev\` before releasing to \`main\`.
- **Scope Check:** Invalid base branch (\`${BASE_REF}\`)

#### Blocking Issues
1. **[Section 2.2] PR Must Target \`dev\`**
   - **Location:** \`PR Metadata (Base Branch)\`
   - **Violation:** Base branch is \`${BASE_REF}\`, expected \`dev\`.
   - **Required Fix:** Click **Edit** next to the PR title on GitHub and change the base branch to \`dev\`, then re-run checks.
EOF
  fi
fi

if [ "$PRECHECK_FAILED" -eq 0 ]; then
  MERGEABLE_STATE=$(jq -r '.mergeable // "UNKNOWN"' "$OUT_DIR/pr_meta.json")
  BASE_REF=$(jq -r '.baseRefName // "dev"' "$OUT_DIR/pr_meta.json")
  if [ "$MERGEABLE_STATE" = "UNKNOWN" ]; then
    for wait_sec in 3 4 5; do
      sleep "$wait_sec"
      RETRY_M=$(gh pr view "$PR_NUMBER" --repo "$GITHUB_REPOSITORY" --json mergeable --jq '.mergeable // "UNKNOWN"' 2>/dev/null || echo "UNKNOWN")
      if [ -n "$RETRY_M" ] && [ "$RETRY_M" != "UNKNOWN" ]; then
        MERGEABLE_STATE="$RETRY_M"
        break
      fi
    done
  fi
  if [ "$MERGEABLE_STATE" = "CONFLICTING" ]; then
    PRECHECK_FAILED=1
    cat <<EOF > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** Pre-review guardrail (Merge Conflicts)

This pull request has merge conflicts with \`${BASE_REF}\` that must be resolved before review or merge.

#### Issue Alignment
- **Linked Issue:** Not evaluated (resolve merge conflicts first)
- **Requirements / Tasks Match:** Blocked by merge conflicts with \`${BASE_REF}\`.
- **Scope Check:** Branch has unresolved conflicts

#### Blocking Issues
1. **[Section 2.2] Merge Conflicts with \`${BASE_REF}\`**
   - **Location:** \`PR Branch\`
   - **Violation:** GitHub reports merge conflicts against \`${BASE_REF}\` (\`mergeable = CONFLICTING\`).
   - **Required Fix:** Pull the latest \`${BASE_REF}\`, resolve the conflict markers in your editor, commit, and push:
     \`\`\`bash
     git fetch origin ${BASE_REF}
     git merge origin/${BASE_REF}
     # Resolve any <<<<<<< / ======= / >>>>>>> conflict markers, then:
     git add .
     git commit -m "chore: merge ${BASE_REF} and resolve conflicts"
     git push
     \`\`\`
EOF
  fi
fi

if [ "$PRECHECK_FAILED" -eq 0 ] && [ "$IS_RELEASE_PR" -eq 0 ]; then
  ISSUE_COUNT=$(jq 'length' "$OUT_DIR/linked_issues_detail.json")
  if [ "$ISSUE_COUNT" -eq 0 ]; then
    PRECHECK_FAILED=1
    HEAD_REF=$(jq -r '.headRefName // ""' "$OUT_DIR/pr_meta.json")
    SUGGESTION_TEXT=""
    if [[ "$HEAD_REF" =~ ^([a-zA-Z_-]+)/([0-9]+)(-|$) ]]; then
      BRANCH_ISSUE_NUM="${BASH_REMATCH[2]}"
      SUGGEST_JSON=$(gh api "repos/${REPO_OWNER}/${REPO_NAME}/issues/${BRANCH_ISSUE_NUM}" 2>/dev/null || true)
      if [ -n "$SUGGEST_JSON" ] && ! printf '%s' "$SUGGEST_JSON" | jq -e '.pull_request != null' >/dev/null 2>&1; then
        SUGGEST_TITLE=$(printf '%s' "$SUGGEST_JSON" | jq -r '.title // empty' | tr '\r\n' ' ')
        SUGGESTION_TEXT="Your branch \`${HEAD_REF}\` points to issue \`#${BRANCH_ISSUE_NUM}\` (${SUGGEST_TITLE}). Add \`Closes #${BRANCH_ISSUE_NUM}\` to the PR description (or \`Refs #${BRANCH_ISSUE_NUM}\` for partial work) and re-run checks."
      fi
    fi

    if [ -n "$SUGGESTION_TEXT" ]; then
      cat <<EOF > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** None linked (hint: #${BRANCH_ISSUE_NUM})

This pull request cannot be merged because no valid linked GitHub Issue was found in the PR description.

#### Issue Alignment
- **Linked Issue:** None (\`missing\`)
- **Requirements / Tasks Match:** Cannot verify PR changes without a linked GitHub Issue.
- **Scope Check:** Unlinked PR

#### Blocking Issues
1. **[Section 2.2] Missing Linked GitHub Issue**
   - **Location:** \`PR Metadata (Description)\`
   - **Violation:** PR description must reference a valid GitHub Issue using \`Closes #<issue-number>\` (or \`Fixes #<id>\` / \`Resolves #<id>\` when completing an issue, or \`Refs #<id>\` for partial work).
   - **Required Fix:** ${SUGGESTION_TEXT}
EOF
    else
      cat <<'EOF' > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** None linked

This pull request cannot be merged because no valid linked GitHub Issue was found in the PR description.

#### Issue Alignment
- **Linked Issue:** None (`missing`)
- **Requirements / Tasks Match:** Cannot verify PR changes without a linked GitHub Issue.
- **Scope Check:** Unlinked PR

#### Blocking Issues
1. **[Section 2.2] Missing Linked GitHub Issue**
   - **Location:** `PR Metadata (Description)`
   - **Violation:** PR description must reference a valid GitHub Issue using `Closes #<issue-number>` (or `Fixes #<id>` / `Resolves #<id>` when completing an issue, or `Refs #<id>` for partial work).
   - **Required Fix:** Add `Closes #<issue-number>` (or `Refs #<issue-number>` if partial) to the PR description and re-run checks.
EOF
    fi
  elif [ -n "$CONFLICTING_LINK_ISSUES" ]; then
    PRECHECK_FAILED=1
    cat <<EOF > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** Conflicting link keywords (${CONFLICTING_LINK_ISSUES})

This pull request references ${CONFLICTING_LINK_ISSUES} with **both** a closing keyword (\`Closes\`/\`Fixes\`/\`Resolves\`) and a partial keyword (\`Refs\`/\`Related to\`/\`Part of\`).

#### Issue Alignment
- **Linked Issue:** ${CONFLICTING_LINK_ISSUES} (ambiguous keyword mix)
- **Requirements / Tasks Match:** Ambiguous whether the PR should close ${CONFLICTING_LINK_ISSUES} or keep it open.
- **Scope Check:** Conflicting issue link syntax

#### Blocking Issues
1. **[Section 2.2] Conflicting \`Closes\` and \`Refs\` Keywords on Same Issue**
   - **Location:** \`PR Metadata (Description)\`
   - **Violation:** ${CONFLICTING_LINK_ISSUES} cannot use both closing and partial keywords in the same PR description.
   - **Required Fix:** Keep only \`Refs #<id>\` if work remains (delete \`Closes #<id>\`), or keep only \`Closes #<id>\` if all tasks on the issue are finished.
EOF
  else
    CLOSED_TARGET=$(jq -r '.[] | select(.mode == "closes" and .state == "CLOSED") | "#\(.number) (\(.title))"' "$OUT_DIR/linked_issues_detail.json" | head -n 1 || true)
    if [ -n "$CLOSED_TARGET" ]; then
      PRECHECK_FAILED=1
      cat <<EOF > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** ${CLOSED_TARGET}

This pull request cannot be merged because a closing keyword (\`Closes\` / \`Fixes\` / \`Resolves\`) targets an issue that is already \`CLOSED\`.

#### Issue Alignment
- **Linked Issue:** ${CLOSED_TARGET} (\`closes\`)
- **Requirements / Tasks Match:** Target issue is already \`CLOSED\`.
- **Scope Check:** Invalid closing target

#### Blocking Issues
1. **[Section 2.2] Closing Keyword Targets Already-Closed Issue**
   - **Location:** \`PR Metadata (Description)\`
   - **Violation:** ${CLOSED_TARGET} is already \`CLOSED\`. Using \`Closes\`/\`Fixes\`/\`Resolves\` on a closed issue prevents clear follow-up tracking.
   - **Required Fix:** Reopen the issue if original work was incomplete, link a new follow-up issue, or change the keyword to \`Refs #<id>\` if this PR is supplementary.
EOF
    fi
  fi
fi

if [ "$PRECHECK_FAILED" -eq 0 ] && [ "$IS_RELEASE_PR" -eq 0 ]; then
  UI_FILES=$(python3 - "$OUT_DIR/changed_files.txt" "$OUT_DIR/pr_filtered.diff" "${BASE_REF:-dev}" <<'PY'
import re, subprocess, sys
from pathlib import Path

changed = [ln.strip() for ln in Path(sys.argv[1]).read_text(encoding="utf-8", errors="replace").splitlines() if ln.strip()]
diff_txt = Path(sys.argv[2]).read_text(encoding="utf-8", errors="replace")
base_ref = sys.argv[3]

deleted = set()
try:
    d_res = subprocess.run(["git", "diff", "--name-only", "--diff-filter=D", f"origin/{base_ref}...HEAD"], capture_output=True, text=True)
    if d_res.returncode == 0:
        deleted = {ln.strip() for ln in d_res.stdout.splitlines() if ln.strip()}
except Exception:
    pass

angular_dirs = []
try:
    ls_res = subprocess.run(["git", "ls-files", "*angular.json", "**/angular.json"], capture_output=True, text=True)
    if ls_res.returncode == 0:
        for line in ls_res.stdout.splitlines():
            p = line.strip()
            if p:
                d = p.rsplit("/", 1)[0] if "/" in p else ""
                angular_dirs.append(d)
except Exception:
    pass

inline_ui_files = set()
cur_file = ""
for line in diff_txt.splitlines():
    if line.startswith("diff --git "):
        m = re.match(r"^diff --git a/(.*?) b/(.*?)(?:\r?\n|$)", line)
        cur_file = m.group(2).strip('"') if m else ""
    elif line.startswith("+") and not line.startswith("+++"):
        low_cur = cur_file.lower()
        if (
            low_cur.endswith(".ts")
            and not low_cur.endswith((".spec.ts", ".test.ts"))
            and not re.search(r"(^|/)(tests?|__tests__)(/|$)", low_cur)
            and re.search(r"@Component\b|\b(template|templateUrl|styles|styleUrl|styleUrls)\s*:", line)
        ):
            inline_ui_files.add(cur_file)

def is_frontend_asset(p: str) -> bool:
    low = p.lower()
    if re.search(r"(^|/)(bin|obj|node_modules|\.angular|dist)(/|$)", low):
        return False
    if low.endswith(".component.ts") or p in inline_ui_files:
        return True
    if not low.endswith((".html", ".scss", ".css")):
        return False
    if re.search(r"(^|/)(sitetrack\.(core|infra)|email|mail|templates?)(/|$)", low) and not re.search(r"(^|/)(clientapp|src/app)(/|$)", low):
        return False
    if re.search(r"(^|/)(frontend|client|clientapp|web|ui|src/app|sitetrack\.(web|ui|client))(/|$)", low):
        return True
    for ad in angular_dirs:
        if ad == "" or low.startswith(ad.lower() + "/"):
            return True
    return False

for f in changed:
    if f in deleted:
        continue
    if is_frontend_asset(f):
        print(f)
PY
)
  if [ -n "$UI_FILES" ]; then
    COMBINED_EVIDENCE="${PR_BODY_STRIPPED:-$PR_BODY}"$'\n'"${PR_COMMENTS_TEXT:-}"
    if ! python3 - "$COMBINED_EVIDENCE" <<'PY'
import re, sys
txt = sys.argv[1]
patterns = [
    r"!\[[^]]*\]\([^)\s]+\)",
    r"<img\b[^>]*\bsrc\s*=\s*['\"][^'\"]+['\"]",
    r"https?://github\.com/user-attachments/",
    r"https?://[^\s)>\"']+\.(?:png|jpe?g|gif|webp|mp4|mov|webm)(?:\?[^\s)>\"']*)?",
]
sys.exit(0 if any(re.search(p, txt, re.I) for p in patterns) else 1)
PY
    then
      PRECHECK_FAILED=1
      UI_LIST=$(printf '%s\n' "$UI_FILES" | head -n 10 | sed 's/^/     - `/' | sed 's/$/`/')
      cat <<EOF > "$OUT_DIR/precheck_reject.md"
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** Pre-review guardrail (Missing UI Screenshot)

This pull request modifies Angular UI templates, components, or stylesheets without attaching screenshot or screen-recording evidence.

#### Issue Alignment
- **Linked Issue:** Evaluated after UI screenshot evidence is attached
- **Requirements / Tasks Match:** Blocked by missing frontend visual verification evidence.
- **Scope Check:** Contains Angular UI changes without visual proof

#### Blocking Issues
1. **[Section 2.2] Missing Frontend UI Screenshot or Recording**
   - **Location:**
${UI_LIST}
   - **Violation:** Any PR modifying frontend templates, components, or styles must include embedded screenshot or video evidence in the PR description or comments.
   - **Required Fix:** Drag and drop a screenshot or short screen recording into Section 3 (**Screenshots**) of the PR description (or into a PR comment), then edit the PR or comment \`retry\`.
EOF
    fi
  fi
fi

printf '%s\n' "$PRECHECK_FAILED" > "$OUT_DIR/precheck_failed.flag"
printf '%s\n' "$IS_RELEASE_PR" > "$OUT_DIR/is_release_pr.flag"
printf '%s\n' "$UNAUTHORIZED_MAIN" > "$OUT_DIR/unauthorized_main.flag"

# 4) Build Targeted Repo Context (file list + relevant pre-existing files not fully shown in diff)
{
  echo "=== REPOSITORY FILE TREE ==="
  git ls-files | grep -vE '^\.git/' | head -n 250 || true
  echo ""
  echo "=== TARGETED EXISTING CONTEXT FILES ==="
} > "$OUT_DIR/repo_context.txt"

TOTAL_BYTES=$(wc -c < "$OUT_DIR/repo_context.txt")
ADDED_FILES="|"

append_context_file() {
  local path="${1//$'\r'/}"
  [ -f "$path" ] || return 0
  case "$ADDED_FILES" in
    *"|$path|"*) return 0 ;;
  esac

  # Skip files that are newly added in the PR (already shown in full in pr.diff)
  if printf '%s\n' "$CHANGED_FILES" | grep -qxF "$path" \
    && git diff --summary "origin/${GITHUB_BASE_REF:-dev}...HEAD" -- "$path" 2>/dev/null | grep -q '^ create mode'; then
    return 0
  fi

  [ "$TOTAL_BYTES" -ge "$MAX_CONTEXT_BYTES" ] && return 0

  local header=$'\n--- FILE: '"$path"$' ---\n'
  local snippet
  snippet=$(head -c "$MAX_FILE_BYTES" "$path")
  local fsize
  fsize=$(wc -c < "$path")
  local block="${header}${snippet}"
  if [ "$fsize" -gt "$MAX_FILE_BYTES" ]; then
    block="${block}"$'\n...(truncated)'
  fi
  block="${block}"$'\n'

  local block_bytes=${#block}
  if [ $((TOTAL_BYTES + block_bytes)) -le "$MAX_CONTEXT_BYTES" ]; then
    printf '%s' "$block" >> "$OUT_DIR/repo_context.txt"
    TOTAL_BYTES=$((TOTAL_BYTES + block_bytes))
    ADDED_FILES="${ADDED_FILES}${path}|"
  fi
}

# Always include key shared infrastructure contracts if present
for core_file in \
  "backend/SiteTrack.Core/Exceptions/AppExceptions.cs" \
  "backend/SiteTrack.API/Middleware/GlobalExceptionHandler.cs" \
  "backend/SiteTrack.Infra/Storage/LocalFileStorageService.cs" \
  "backend/SiteTrack.API/Program.cs"; do
  append_context_file "$core_file"
done

# Discover stems from changed files (e.g., DailyReportsController.cs -> DailyReport)
STEMS=()
while IFS= read -r cpath; do
  [ -z "$cpath" ] && continue
  base=$(basename "$cpath")
  stem="${base%.*}"
  stem=$(printf '%s' "$stem" | sed -E 's/(Controller|Service|Repository|Mapping|Configuration|Dtos?|Validator)$//')
  stem="${stem#I}"
  singular="${stem%s}"
  [ -n "$stem" ] && STEMS+=("$stem")
  [ -n "$singular" ] && [ "$singular" != "$stem" ] && STEMS+=("$singular")
done <<< "$CHANGED_FILES"

# Match existing Entities, EF Configurations, Interfaces, API Controllers/DTOs, and Angular files for touched stems
if [ "${#STEMS[@]}" -gt 0 ]; then
  shopt -s nocasematch
  while IFS= read -r repo_file; do
    [ -z "$repo_file" ] && continue
    for st in "${STEMS[@]}"; do
      [ ${#st} -lt 3 ] && continue
      [[ "$st" =~ ^[A-Za-z0-9_-]+$ ]] || continue
      if [[ "$repo_file" =~ (^|/)(Entities|Configurations|Repository|Service|Controllers|Dtos|DTOs|Services|Filters|Auth|Validators|Extensions)/I?${st} ]] \
        || [[ "$repo_file" =~ (^|/)src/app/.*${st}.*\.(service|guard|interceptor|model|dto|resolver)\.ts$ ]]; then
        append_context_file "$repo_file"
        break
      fi
    done
  done < <(git ls-files 'backend/SiteTrack.Core/**' 'backend/SiteTrack.Infra/**' 'backend/SiteTrack.API/**' '*src/app/**' '**/src/app/**' 2>/dev/null || true)
  shopt -u nocasematch
fi

while IFS= read -r route_file; do
  [ -n "$route_file" ] && append_context_file "$route_file"
done < <(git ls-files '*app.routes.ts' '**/app.routes.ts' '*app.config.ts' '**/app.config.ts' 2>/dev/null || true)

# Include any existing files explicitly referenced inside linked issue bodies
while IFS= read -r mentioned; do
  [ -n "$mentioned" ] && append_context_file "$mentioned"
done < <(jq -r '.[].body' "$OUT_DIR/linked_issues_detail.json" 2>/dev/null \
  | grep -oE '[A-Za-z0-9_.-]+(/[A-Za-z0-9_.-]+)+\.(cs|ts|html|scss|json)' || true)

echo "Collected $(jq 'length' "$OUT_DIR/linked_issues_detail.json") linked issue(s), precheck_failed=${PRECHECK_FAILED}, context_bytes=${TOTAL_BYTES}."
