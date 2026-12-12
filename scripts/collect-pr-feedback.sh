#!/usr/bin/env bash
# Writes the owner's pull request feedback since the head commit, plus the reviewer's findings,
# to $OUT as markdown, and sets the step output "count" to the number of owner comments.
# Used by .github/workflows/agent-fix.yml. Needs: GH_TOKEN, GITHUB_REPOSITORY, PR, OWNER, HEAD_SHA, OUT.
set -euo pipefail

since=$(gh api "repos/$GITHUB_REPOSITORY/commits/$HEAD_SHA" --jq .commit.committer.date)

# Each source becomes a JSON array of { heading, body } records, so comments are counted as records,
# not by scanning their text (a comment body can contain markdown headings of its own).
records() { gh api --paginate "repos/$GITHUB_REPOSITORY/$1" | jq -s --arg o "$OWNER" --arg s "$since" "add // [] | $2"; }

owner=$(jq -s 'add' \
  <(records "pulls/$PR/comments" '[.[] | select(.user.login == $o and .created_at > $s)
      | { heading: "\(.path):\(.line // .original_line)", body }]') \
  <(records "pulls/$PR/reviews" '[.[] | select(.user.login == $o and .submitted_at > $s and .body != "")
      | { heading: "Review (\(.state))", body }]') \
  <(records "issues/$PR/comments" '[.[] | select(.user.login == $o and .created_at > $s)
      | { heading: "Comment", body }]'))
reviewer=$(records "pulls/$PR/comments" '[.[] | select(.user.login == "claude[bot]")
      | { heading: "\(.path):\(.line // .original_line)", body }]')

count=$(jq 'length' <<< "$owner")
as_markdown='.[] | "### \(.heading)\n\(.body)\n"'

{
  echo "# Maintainer feedback since the last commit ($since)"
  echo
  jq -r "$as_markdown" <<< "$owner"
  echo "# Reviewer findings (context)"
  echo
  jq -r "$as_markdown" <<< "$reviewer"
} > "$OUT"

echo "Owner comments since $since: $count"
echo "count=$count" >> "${GITHUB_OUTPUT:-/dev/null}"
