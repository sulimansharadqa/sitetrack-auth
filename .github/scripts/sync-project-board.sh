#!/usr/bin/env bash
set -euo pipefail

PROJECT_OWNER="${PROJECT_OWNER:-sulimansharadqa}"
PROJECT_NUMBER="${PROJECT_NUMBER:-2}"
TARGET_STATUS=""
STATUS_IF_OPEN=""
STATUS_IF_OPEN_PR=""
ISSUE_NUMBER=""
ISSUES_FILE=""
BRANCH_NAME=""
PR_NUMBER=""
IF_OPEN_ONLY=0
ONLY_IF_STATUS=""
SKIP_IF_OPEN_PR=0
SAVE_ISSUES_FILE=""

usage() {
  cat <<'EOF' >&2
Usage: sync-project-board.sh --status <status> [options]
  --status <name>                 Target Status column (To Do | In Progress | In Review | Done)
  --status-if-open <name>         Alternate target Status when an issue stays OPEN (e.g. Refs merge -> In Progress)
  --status-if-other-open-pr <name> Target Status when an issue stays OPEN and another non-draft PR is open (e.g. In Review)
  --owner <login>                 GitHub Project owner (default: sulimansharadqa)
  --project <number>         GitHub Project number (default: 3)
  --issue <number>           Target issue number
  --issues-file <path>       File containing one issue number per line
  --branch <name>            Resolve issue(s) from branch name / linkedBranches
  --pr <number>              Resolve issue(s) from PR closingIssuesReferences / branch / text
  --if-open-only             Only update issues whose state is OPEN
  --only-if-status <csv>     Only update if current board Status matches one of CSV (empty/unset allowed)
  --skip-if-open-pr          Skip if an open PR already references the issue
  --save-issues-file <path>  Write resolved issue numbers to file (one per line)
EOF
}

while [ "$#" -gt 0 ]; do
  case "$1" in
    --status) TARGET_STATUS="$2"; shift 2 ;;
    --status-if-open) STATUS_IF_OPEN="$2"; shift 2 ;;
    --status-if-other-open-pr) STATUS_IF_OPEN_PR="$2"; shift 2 ;;
    --owner) PROJECT_OWNER="$2"; shift 2 ;;
    --project) PROJECT_NUMBER="$2"; shift 2 ;;
    --issue) ISSUE_NUMBER="$2"; shift 2 ;;
    --issues-file) ISSUES_FILE="$2"; shift 2 ;;
    --branch) BRANCH_NAME="$2"; shift 2 ;;
    --pr) PR_NUMBER="$2"; shift 2 ;;
    --if-open-only) IF_OPEN_ONLY=1; shift ;;
    --only-if-status) ONLY_IF_STATUS="$2"; shift 2 ;;
    --skip-if-open-pr) SKIP_IF_OPEN_PR=1; shift ;;
    --save-issues-file) SAVE_ISSUES_FILE="$2"; shift 2 ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; usage; exit 2 ;;
  esac
done

if [ -z "$TARGET_STATUS" ]; then
  echo "Error: --status is required." >&2
  usage
  exit 2
fi

if [ -z "${GITHUB_REPOSITORY:-}" ]; then
  echo "Error: GITHUB_REPOSITORY environment variable is required." >&2
  exit 2
fi

REPO_OWNER="${GITHUB_REPOSITORY%%/*}"
REPO_NAME="${GITHUB_REPOSITORY#*/}"

PROJECT_TOKEN="${GH_TOKEN:-${PROJECTS_TOKEN:-}}"
REPO_TOKEN="${PR_READ_TOKEN:-${PROJECT_TOKEN:-}}"

normalize_text() {
  printf '%s' "$1" | tr '[:upper:]' '[:lower:]' | tr -d ' _-'
}

RESOLVED_ISSUES=()
SEEN_ISSUES="|"
CLOSING_ISSUES="|"
add_issue() {
  local num="${1//$'\r'/}"
  [[ "$num" =~ ^[0-9]+$ ]] || return 0
  case "$SEEN_ISSUES" in
    *"|$num|"*) return 0 ;;
  esac
  SEEN_ISSUES="${SEEN_ISSUES}${num}|"
  RESOLVED_ISSUES+=("$num")
}

issue_exists_in_repo() {
  local num="$1"
  [ -n "$REPO_TOKEN" ] || return 1
  local out
  out=$(GH_TOKEN="$REPO_TOKEN" gh api "repos/${REPO_OWNER}/${REPO_NAME}/issues/${num}" \
    --jq 'select(.pull_request == null) | .number' 2>/dev/null || true)
  [ -n "${out//$'\r'/}" ]
}

resolve_fr_to_issues() {
  local fr_num="$1"
  [ -n "$REPO_TOKEN" ] || return 0
  local stripped=$((10#$fr_num))
  local issues_json
  issues_json=$(GH_TOKEN="$REPO_TOKEN" gh issue list \
    --repo "$GITHUB_REPOSITORY" \
    --state open \
    --limit 100 \
    --json number,title 2>/dev/null || echo '[]')

  local regex="(^|[^A-Za-z0-9])FR[-_]?0*${stripped}([^0-9]|$)"
  while IFS= read -r matched_num; do
    [ -n "$matched_num" ] && add_issue "$matched_num"
  done < <(printf '%s' "$issues_json" | jq -r --arg re "$regex" '
    .[] | select(.title | test($re; "i")) | .number
  ' 2>/dev/null || true)
}

resolve_branch_issues() {
  local raw_branch="$1"
  local branch="${raw_branch#refs/heads/}"
  [ -z "$branch" ] && return 0

  if [ -n "$REPO_TOKEN" ]; then
    local linked_json
    linked_json=$(GH_TOKEN="$REPO_TOKEN" gh api graphql \
      -f owner="$REPO_OWNER" \
      -f repo="$REPO_NAME" \
      -f query='
        query($owner: String!, $repo: String!) {
          repository(owner: $owner, name: $repo) {
            issues(states: OPEN, first: 100, orderBy: {field: UPDATED_AT, direction: DESC}) {
              nodes {
                number
                linkedBranches(first: 10) {
                  nodes {
                    ref {
                      name
                    }
                  }
                }
              }
            }
          }
        }' 2>/dev/null || true)

    if [ -n "$linked_json" ]; then
      while IFS= read -r n; do
        [ -n "$n" ] && add_issue "$n"
      done < <(printf '%s' "$linked_json" | jq -r --arg br "$branch" '
        .data.repository.issues.nodes[]?
        | select(any(.linkedBranches.nodes[]?; .ref.name == $br))
        | .number
      ' 2>/dev/null || true)
    fi
  fi

  if [ "${#RESOLVED_ISSUES[@]}" -gt 0 ]; then
    return 0
  fi

  shopt -s nocasematch
  while IFS= read -r hash_num; do
    if [ -n "$hash_num" ] && issue_exists_in_repo "$hash_num"; then
      add_issue "$hash_num"
    fi
  done < <(printf '%s\n' "$branch" | grep -oE '#[0-9]+' | tr -d '#' || true)

  if [ "${#RESOLVED_ISSUES[@]}" -gt 0 ]; then
    shopt -u nocasematch
    return 0
  fi

  local candidate_num=""
  local fr_re='(^|[^a-zA-Z0-9])fr[-_]?([0-9]+)([^0-9]|$)'
  local trailing_re='(^|[/._(-])([0-9]+)\)?$'
  if [[ "$branch" =~ ^([^/]+/)?([0-9]+)([-_].*)?$ ]]; then
    candidate_num="${BASH_REMATCH[2]}"
  elif [[ "$branch" =~ (^|[/._-])issue[-_/]?([0-9]+)([^0-9]|$) ]]; then
    candidate_num="${BASH_REMATCH[2]}"
  elif [[ "$branch" =~ $fr_re ]]; then
    resolve_fr_to_issues "${BASH_REMATCH[2]}"
    if [ "${#RESOLVED_ISSUES[@]}" -gt 0 ]; then
      shopt -u nocasematch
      return 0
    fi
  elif [[ "$branch" =~ $trailing_re ]]; then
    candidate_num="${BASH_REMATCH[2]}"
  fi

  if [ -n "$candidate_num" ] && issue_exists_in_repo "$candidate_num"; then
    add_issue "$candidate_num"
    shopt -u nocasematch
    return 0
  fi

  if [[ "$branch" =~ (^|[^a-zA-Z0-9])fr[-_]?([0-9]+)([^0-9]|$) ]]; then
    resolve_fr_to_issues "${BASH_REMATCH[2]}"
  fi
  shopt -u nocasematch
}

resolve_pr_issues() {
  local pr_num="$1"
  [ -n "$REPO_TOKEN" ] || return 0

  local pr_json
  pr_json=$(GH_TOKEN="$REPO_TOKEN" gh pr view "$pr_num" \
    --repo "$GITHUB_REPOSITORY" \
    --json number,title,body,headRefName,state,closingIssuesReferences 2>/dev/null || true)

  [ -z "$pr_json" ] && return 0
  if [ "$(printf '%s' "$pr_json" | jq -r '.state // ""' 2>/dev/null || echo "")" = "MERGED" ]; then
    PR_IS_MERGED="true"
  else
    PR_IS_MERGED="false"
  fi

  while IFS= read -r n; do
    if [ -n "$n" ]; then
      add_issue "$n"
      CLOSING_ISSUES="${CLOSING_ISSUES}${n//$'\r'/}|"
    fi
  done < <(printf '%s' "$pr_json" | jq -r '.closingIssuesReferences[]?.number' 2>/dev/null || true)

  local pr_body pr_title pr_body_clean
  pr_body=$(printf '%s' "$pr_json" | jq -r '.body // empty')
  pr_title=$(printf '%s' "$pr_json" | jq -r '.title // empty')
  pr_body_clean=$(printf '%s' "$pr_body" | python3 -c 'import re,sys; t=sys.stdin.read(); t=re.sub(r"<!--.*?-->","",t,flags=re.S); t=re.sub(r"(?m)^[ \t]*(```|~~~)[^\n]*\n.*?^[ \t]*\1[^\n]*","",t,flags=re.S); t=re.sub(r"`+[^`\n]*`+","",t); sys.stdout.write(t)' 2>/dev/null || printf '%s' "$pr_body")

  # Always collect explicit linking keywords (Closes/Fixes/Resolves/Refs #N) even when
  # closingIssuesReferences already populated one issue, so mixed PRs update all linked issues.
  while IFS= read -r ref_num; do
    if [ -n "$ref_num" ] && issue_exists_in_repo "$ref_num"; then
      add_issue "$ref_num"
    fi
  done < <(printf '%s\n%s\n' "$pr_body_clean" "$pr_title" \
    | grep -oiE '(close[sd]?|fix(e[sd])?|resolve[sd]?|refs?|related[[:space:]]+to|part[[:space:]]+of)[[:space:]:]+#[0-9]+' \
    | grep -oE '[0-9]+' || true)

  if [ "${#RESOLVED_ISSUES[@]}" -eq 0 ]; then
    local head_ref
    head_ref=$(printf '%s' "$pr_json" | jq -r '.headRefName // empty')
    if [ -n "$head_ref" ]; then
      resolve_branch_issues "$head_ref"
    fi
  fi

  if [ "${#RESOLVED_ISSUES[@]}" -eq 0 ]; then
    while IFS= read -r title_num; do
      if [ -n "$title_num" ] && issue_exists_in_repo "$title_num"; then
        add_issue "$title_num"
      fi
    done < <(printf '%s\n' "$pr_title" | grep -oE '#[0-9]+' | tr -d '#' || true)

    if [ "${#RESOLVED_ISSUES[@]}" -eq 0 ]; then
      shopt -s nocasematch
      if [[ "$pr_title" =~ (^|[^a-zA-Z0-9])fr-([0-9]+)([^0-9]|$) ]]; then
        resolve_fr_to_issues "${BASH_REMATCH[2]}"
      fi
      shopt -u nocasematch
    fi
  fi
}

if [ -n "$ISSUE_NUMBER" ]; then
  add_issue "$ISSUE_NUMBER"
fi

if [ -n "$ISSUES_FILE" ] && [ -f "$ISSUES_FILE" ]; then
  while IFS= read -r line; do
    line="${line//$'\r'/}"
    [ -n "$line" ] && add_issue "$line"
  done < "$ISSUES_FILE"
fi

if [ -n "$BRANCH_NAME" ]; then
  resolve_branch_issues "$BRANCH_NAME"
fi

if [ -n "$PR_NUMBER" ]; then
  resolve_pr_issues "$PR_NUMBER"
fi

if [ -n "$SAVE_ISSUES_FILE" ]; then
  mkdir -p "$(dirname "$SAVE_ISSUES_FILE")"
  : > "$SAVE_ISSUES_FILE"
  for n in "${RESOLVED_ISSUES[@]+"${RESOLVED_ISSUES[@]}"}"; do
    printf '%s\n' "$n" >> "$SAVE_ISSUES_FILE"
  done
fi

if [ "${#RESOLVED_ISSUES[@]}" -eq 0 ]; then
  echo "No linked issue found; skipping SiteTrack Board (#${PROJECT_NUMBER}) sync."
  exit 0
fi

echo "Resolved issue(s) for '${TARGET_STATUS}': ${RESOLVED_ISSUES[*]}"

if [ -z "$PROJECT_TOKEN" ]; then
  echo "::warning::PROJECTS_TOKEN secret is not configured; cannot update SiteTrack Board (#${PROJECT_NUMBER}) status to '${TARGET_STATUS}' for issue(s): ${RESOLVED_ISSUES[*]}."
  exit 0
fi

TMP_ERR=$(mktemp)
trap 'rm -f "$TMP_ERR"' EXIT

fetch_project_json() {
  local scope="$1"
  GH_TOKEN="$PROJECT_TOKEN" gh api graphql \
    -f login="$PROJECT_OWNER" \
    -F number="$PROJECT_NUMBER" \
    -f query="
      query(\$login: String!, \$number: Int!) {
        ${scope}(login: \$login) {
          projectV2(number: \$number) {
            id
            title
            fields(first: 30) {
              nodes {
                ... on ProjectV2SingleSelectField {
                  id
                  name
                  options {
                    id
                    name
                  }
                }
              }
            }
          }
        }
      }" 2>"$TMP_ERR"
}

PROJECT_ID=""
FIELD_ID=""
FIELD_NAME=""
PROJECT_JSON=""

set +e
PROJECT_JSON=$(fetch_project_json "user")
GQL_EXIT=$?
set -e

if [ "$GQL_EXIT" -eq 0 ]; then
  PROJECT_ID=$(printf '%s' "$PROJECT_JSON" | jq -r '.data.user.projectV2.id // empty')
fi

if [ -z "$PROJECT_ID" ]; then
  set +e
  ORG_JSON=$(fetch_project_json "organization")
  ORG_EXIT=$?
  set -e
  if [ "$ORG_EXIT" -eq 0 ]; then
    ORG_PID=$(printf '%s' "$ORG_JSON" | jq -r '.data.organization.projectV2.id // empty')
    if [ -n "$ORG_PID" ]; then
      PROJECT_JSON="$ORG_JSON"
      PROJECT_ID="$ORG_PID"
      PROJECT_SCOPE="organization"
    fi
  fi
else
  PROJECT_SCOPE="user"
fi

if [ -z "$PROJECT_ID" ]; then
  echo "Error: Unable to read GitHub Project #${PROJECT_NUMBER} for owner '${PROJECT_OWNER}'." >&2
  cat "$TMP_ERR" >&2 || true
  exit 1
fi

STATUS_FIELD_JSON=$(printf '%s' "$PROJECT_JSON" | jq -c --arg scope "$PROJECT_SCOPE" '
  .data[$scope].projectV2.fields.nodes[]
  | select(.name != null and (.name | ascii_downcase) == "status")
' | head -n 1)

FIELD_ID=$(printf '%s' "$STATUS_FIELD_JSON" | jq -r '.id // empty')
FIELD_NAME=$(printf '%s' "$STATUS_FIELD_JSON" | jq -r '.name // empty')

if [ -z "$FIELD_ID" ]; then
  echo "Error: Single-select 'Status' field not found on Project #${PROJECT_NUMBER}." >&2
  exit 1
fi

resolve_option_id() {
  local want_norm="$1"
  printf '%s' "$STATUS_FIELD_JSON" | jq -r --arg t "$want_norm" '
    .options[]?
    | select((.name | ascii_downcase | gsub("[ _-]"; "")) == $t)
    | .id
  ' | head -n 1
}

TARGET_NORM=$(normalize_text "$TARGET_STATUS")
OPTION_ID=$(resolve_option_id "$TARGET_NORM")

if [ -z "$OPTION_ID" ]; then
  echo "Error: Status option '${TARGET_STATUS}' not found on Project #${PROJECT_NUMBER}. Available options:" >&2
  printf '%s' "$STATUS_FIELD_JSON" | jq -r '.options[]?.name' >&2
  exit 1
fi

ALT_NORM=""
ALT_OPTION_ID=""
if [ -n "$STATUS_IF_OPEN" ]; then
  ALT_NORM=$(normalize_text "$STATUS_IF_OPEN")
  ALT_OPTION_ID=$(resolve_option_id "$ALT_NORM")
  if [ -z "$ALT_OPTION_ID" ]; then
    echo "Error: Status option '${STATUS_IF_OPEN}' not found on Project #${PROJECT_NUMBER}." >&2
    exit 1
  fi
fi

OPEN_PR_ALT_NORM=""
OPEN_PR_ALT_OPTION_ID=""
if [ -n "$STATUS_IF_OPEN_PR" ]; then
  OPEN_PR_ALT_NORM=$(normalize_text "$STATUS_IF_OPEN_PR")
  OPEN_PR_ALT_OPTION_ID=$(resolve_option_id "$OPEN_PR_ALT_NORM")
  if [ -z "$OPEN_PR_ALT_OPTION_ID" ]; then
    echo "Error: Status option '${STATUS_IF_OPEN_PR}' not found on Project #${PROJECT_NUMBER}." >&2
    exit 1
  fi
fi

OPEN_PRS_JSON=""
if { [ "$SKIP_IF_OPEN_PR" -eq 1 ] || [ -n "$STATUS_IF_OPEN_PR" ]; } && [ -n "$REPO_TOKEN" ]; then
  OPEN_PRS_JSON=$(GH_TOKEN="$REPO_TOKEN" gh pr list \
    --repo "$GITHUB_REPOSITORY" \
    --state open \
    --limit 100 \
    --json number,isDraft,headRefName,body,closingIssuesReferences 2>/dev/null || echo '[]')
fi

status_matches_allowed() {
  local current_norm="$1"
  local allowed_csv="$2"
  local remaining="$allowed_csv"
  local part part_norm
  while :; do
    if [[ "$remaining" == *,* ]]; then
      part="${remaining%%,*}"
      remaining="${remaining#*,}"
      part_norm=$(normalize_text "$part")
      [ "$part_norm" = "unset" ] && part_norm=""
      [ "$current_norm" = "$part_norm" ] && return 0
    else
      part_norm=$(normalize_text "$remaining")
      [ "$part_norm" = "unset" ] && part_norm=""
      [ "$current_norm" = "$part_norm" ] && return 0
      break
    fi
  done
  return 1
}

issue_has_open_pr() {
  local issue_num="$1"
  local exclude_pr="${2:-0}"
  local non_draft_only="${3:-0}"
  [ -z "$OPEN_PRS_JSON" ] && return 1
  if printf '%s' "$OPEN_PRS_JSON" | jq -e --argjson n "$issue_num" --argjson ex "$exclude_pr" --argjson nd "$non_draft_only" '
    any(.[];
      (($ex == 0) or (.number != $ex))
      and (($nd == 0) or ((.isDraft // false) == false))
      and (
        any(.closingIssuesReferences[]?; .number == $n)
        or (.body != null and (.body | test("(^|[^a-z0-9])(close[sd]?|fix(e[sd])?|resolve[sd]?|refs?|related\\s+to|part\\s+of)[\\s:]+#" + ($n|tostring) + "([^0-9]|$)"; "i")))
        or (.headRefName != null and (
          (.headRefName | test("#" + ($n|tostring) + "([^0-9]|$)"; "i"))
          or (.headRefName | test("(^|/)(issue[-_/]?)?" + ($n|tostring) + "([-_]|$)"; "i"))
          or ((.headRefName | test("(^|[^a-z0-9])fr[-_]?" + ($n|tostring) + "\\)?$"; "i") | not)
              and (.headRefName | test("(^|[/._(-])" + ($n|tostring) + "\\)?$"; "i")))
        ))
      )
    )
  ' >/dev/null 2>&1; then
    return 0
  fi
  return 1
}

for NUM in "${RESOLVED_ISSUES[@]}"; do
  ISSUE_JSON=$(GH_TOKEN="$PROJECT_TOKEN" gh api graphql \
    -f owner="$REPO_OWNER" \
    -f repo="$REPO_NAME" \
    -F issueNumber="$NUM" \
    -f statusField="$FIELD_NAME" \
    -f query='
      query($owner: String!, $repo: String!, $issueNumber: Int!, $statusField: String!) {
        repository(owner: $owner, name: $repo) {
          issue(number: $issueNumber) {
            id
            state
            projectItems(first: 20) {
              nodes {
                id
                project {
                  id
                }
                status: fieldValueByName(name: $statusField) {
                  ... on ProjectV2ItemFieldSingleSelectValue {
                    name
                  }
                }
              }
            }
          }
        }
      }')

  ISSUE_ID=$(printf '%s' "$ISSUE_JSON" | jq -r '.data.repository.issue.id // empty')
  ISSUE_STATE=$(printf '%s' "$ISSUE_JSON" | jq -r '.data.repository.issue.state // empty')

  if [ -z "$ISSUE_ID" ]; then
    echo "Issue #${NUM} not found; skipping."
    continue
  fi

  if [ "$IF_OPEN_ONLY" -eq 1 ] && [ "$ISSUE_STATE" != "OPEN" ]; then
    echo "Issue #${NUM} is ${ISSUE_STATE}; skipping transition to '${TARGET_STATUS}'."
    continue
  fi

  if [ "$SKIP_IF_OPEN_PR" -eq 1 ] && issue_has_open_pr "$NUM"; then
    echo "Issue #${NUM} already has an open PR; skipping transition to '${TARGET_STATUS}'."
    continue
  fi

  ISSUE_TARGET_STATUS="$TARGET_STATUS"
  ISSUE_TARGET_NORM="$TARGET_NORM"
  ISSUE_OPTION_ID="$OPTION_ID"
  if { [ -n "$STATUS_IF_OPEN" ] || [ -n "$STATUS_IF_OPEN_PR" ]; } && [ "$ISSUE_STATE" = "OPEN" ]; then
    IS_CLOSING_TARGET=0
    case "$CLOSING_ISSUES" in
      *"|$NUM|"*) IS_CLOSING_TARGET=1 ;;
    esac
    if [ "$IS_CLOSING_TARGET" -eq 1 ] && [ "${PR_IS_MERGED:-false}" = "true" ]; then
      # Closing PR may take a moment to transition the issue to CLOSED on GitHub
      sleep 2
      ISSUE_STATE=$(GH_TOKEN="$PROJECT_TOKEN" gh api "repos/${REPO_OWNER}/${REPO_NAME}/issues/${NUM}" --jq '.state | ascii_upcase' 2>/dev/null || echo "$ISSUE_STATE")
      if [ "$ISSUE_STATE" = "OPEN" ]; then
        echo "Issue #${NUM} is linked via closing keyword on a merged PR; treating as '${TARGET_STATUS}'."
      fi
    fi
    if [ "$IS_CLOSING_TARGET" -eq 0 ] && [ "$ISSUE_STATE" = "OPEN" ]; then
      if [ -n "$STATUS_IF_OPEN_PR" ] && issue_has_open_pr "$NUM" "${PR_NUMBER:-0}" "1"; then
        ISSUE_TARGET_STATUS="$STATUS_IF_OPEN_PR"
        ISSUE_TARGET_NORM="$OPEN_PR_ALT_NORM"
        ISSUE_OPTION_ID="$OPEN_PR_ALT_OPTION_ID"
        echo "Issue #${NUM} remains OPEN and still has another open non-draft PR; targeting '${ISSUE_TARGET_STATUS}'."
      elif [ -n "$STATUS_IF_OPEN" ]; then
        ISSUE_TARGET_STATUS="$STATUS_IF_OPEN"
        ISSUE_TARGET_NORM="$ALT_NORM"
        ISSUE_OPTION_ID="$ALT_OPTION_ID"
        echo "Issue #${NUM} remains OPEN (non-closing reference); targeting '${ISSUE_TARGET_STATUS}' instead of '${TARGET_STATUS}'."
      fi
    fi
  fi

  ITEM_JSON=$(printf '%s' "$ISSUE_JSON" | jq -c --arg pid "$PROJECT_ID" '
    .data.repository.issue.projectItems.nodes[]?
    | select(.project.id == $pid)
  ' | head -n 1)

  ITEM_ID=$(printf '%s' "$ITEM_JSON" | jq -r '.id // empty')
  CURRENT_STATUS=$(printf '%s' "$ITEM_JSON" | jq -r '.status.name // empty')
  CURRENT_NORM=$(normalize_text "$CURRENT_STATUS")

  if [ -n "$ONLY_IF_STATUS" ] && ! status_matches_allowed "$CURRENT_NORM" "$ONLY_IF_STATUS"; then
    echo "Issue #${NUM} has status '${CURRENT_STATUS:-unset}' (allowed: '${ONLY_IF_STATUS}'); skipping transition to '${ISSUE_TARGET_STATUS}'."
    continue
  fi

  if [ -z "$ITEM_ID" ]; then
    echo "Adding Issue #${NUM} to SiteTrack Board (#${PROJECT_NUMBER})..."
    ADD_JSON=$(GH_TOKEN="$PROJECT_TOKEN" gh api graphql \
      -f projectId="$PROJECT_ID" \
      -f contentId="$ISSUE_ID" \
      -f query='
        mutation($projectId: ID!, $contentId: ID!) {
          addProjectV2ItemById(input: {projectId: $projectId, contentId: $contentId}) {
            item {
              id
            }
          }
        }')
    ITEM_ID=$(printf '%s' "$ADD_JSON" | jq -r '.data.addProjectV2ItemById.item.id // empty')
    if [ -z "$ITEM_ID" ]; then
      echo "Error: Failed to add Issue #${NUM} to Project #${PROJECT_NUMBER}." >&2
      exit 1
    fi
  fi

  if [ "$CURRENT_NORM" = "$ISSUE_TARGET_NORM" ]; then
    echo "Issue #${NUM} is already in '${ISSUE_TARGET_STATUS}'."
    continue
  fi

  echo "Moving Issue #${NUM} from '${CURRENT_STATUS:-unset}' -> '${ISSUE_TARGET_STATUS}'..."
  GH_TOKEN="$PROJECT_TOKEN" gh api graphql \
    -f projectId="$PROJECT_ID" \
    -f itemId="$ITEM_ID" \
    -f fieldId="$FIELD_ID" \
    -f optionId="$ISSUE_OPTION_ID" \
    -f query='
      mutation($projectId: ID!, $itemId: ID!, $fieldId: ID!, $optionId: String!) {
        updateProjectV2ItemFieldValue(input: {
          projectId: $projectId
          itemId: $itemId
          fieldId: $fieldId
          value: { singleSelectOptionId: $optionId }
        }) {
          projectV2Item {
            id
          }
        }
      }' >/dev/null

  echo "Updated Issue #${NUM} to '${ISSUE_TARGET_STATUS}' on SiteTrack Board (#${PROJECT_NUMBER})."
done
