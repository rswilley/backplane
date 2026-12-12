#!/usr/bin/env bash
# Writes the owner's pull request feedback since the head commit, plus the reviewer's findings,
# to $OUT as markdown, and sets the step output "count" to the number of owner comments.
# Used by .github/workflows/agent-fix.yml. Needs: GH_TOKEN, GITHUB_REPOSITORY, PR, OWNER, HEAD_SHA, OUT.
set -euo pipefail

api() { gh api --paginate "repos/$GITHUB_REPOSITORY/$1"; }
since=$(gh api "repos/$GITHUB_REPOSITORY/commits/$HEAD_SHA" --jq .commit.committer.date)

owner_inline=$(api "pulls/$PR/comments" | jq -r --arg o "$OWNER" --arg s "$since" \
  '.[] | select(.user.login == $o and .created_at > $s)
       | "### \(.path):\(.line // .original_line)\n\(.body)\n"')
owner_reviews=$(api "pulls/$PR/reviews" | jq -r --arg o "$OWNER" --arg s "$since" \
  '.[] | select(.user.login == $o and .submitted_at > $s and .body != "")
       | "### Review (\(.state))\n\(.body)\n"')
owner_comments=$(api "issues/$PR/comments" | jq -r --arg o "$OWNER" --arg s "$since" \
  '.[] | select(.user.login == $o and .created_at > $s) | "### Comment\n\(.body)\n"')
reviewer_inline=$(api "pulls/$PR/comments" | jq -r \
  '.[] | select(.user.login == "claude[bot]") | "### \(.path):\(.line // .original_line)\n\(.body)\n"')

count=$(printf '%s\n%s\n%s\n' "$owner_inline" "$owner_reviews" "$owner_comments" | grep -c '^### ' || true)

{
  echo "# Maintainer feedback since the last commit ($since)"
  echo
  printf '%s\n%s\n%s\n' "$owner_inline" "$owner_reviews" "$owner_comments"
  echo "# Reviewer findings (context)"
  echo
  printf '%s\n' "$reviewer_inline"
} > "$OUT"

echo "Owner comments since $since: $count"
echo "count=$count" >> "${GITHUB_OUTPUT:-/dev/null}"
