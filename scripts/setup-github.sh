#!/usr/bin/env bash
# Applies the repository settings the factory relies on (docs/factory.md). Safe to run again.
# Usage: scripts/setup-github.sh [owner/repo]   (defaults to the repo of the current directory)
set -euo pipefail

repo="${1:-$(gh repo view --json nameWithOwner --jq .nameWithOwner)}"
echo "Configuring $repo"

echo "- labels"
label() { gh label create "$1" --repo "$repo" --color "$2" --description "$3" --force >/dev/null; }
label "agent:plan"      "5319e7" "Owner only: the agent posts an implementation plan"
label "agent:ready"     "1d76db" "Owner only: the agent implements the issue and opens a PR"
label "agent:fix"       "1d76db" "Owner only: the agent addresses your PR comments since the last commit"
label "agent:working"   "fbca04" "An agent run is in progress"
label "review:changes"  "d93f0b" "The reviewer agent found blocking issues"
label "review:passed"   "0e8a16" "The reviewer agent found no blocking issues"
label "human:review"    "b60205" "Waiting for the maintainer"
label "feature"         "a2eeef" "New behaviour"
label "bug"             "d73a4a" "Something is broken"
label "chore"           "cfd3d7" "Maintenance with no behaviour change"
label "standards"       "bfdadc" "Changes the coding standards"

echo "- merge settings: squash only, PR title as the commit, delete merged branches"
gh repo edit "$repo" --enable-squash-merge --enable-merge-commit=false --enable-rebase-merge=false \
  --delete-branch-on-merge --enable-auto-merge=false --enable-wiki=false >/dev/null
gh api -X PATCH "repos/$repo" -f squash_merge_commit_title=PR_TITLE -f squash_merge_commit_message=PR_BODY >/dev/null

echo "- Actions: read-only default token, workflows can't approve PRs, outside contributors need approval"
gh api -X PUT "repos/$repo/actions/permissions/workflow" \
  -f default_workflow_permissions=read -F can_approve_pull_request_reviews=false >/dev/null
gh api -X PUT "repos/$repo/actions/permissions/fork-pr-contributor-approval" \
  -f approval_policy=all_external_contributors >/dev/null

echo "- security: secret scanning, push protection, Dependabot alerts and security updates"
gh api -X PATCH "repos/$repo" --input - >/dev/null <<'JSON'
{ "security_and_analysis": {
    "secret_scanning": { "status": "enabled" },
    "secret_scanning_push_protection": { "status": "enabled" } } }
JSON
gh api -X PUT "repos/$repo/vulnerability-alerts" >/dev/null
gh api -X PUT "repos/$repo/automated-security-fixes" >/dev/null

echo "- ruleset for main: PR + code owner approval + green CI, no force pushes or deletion"
ruleset=$(cat <<'JSON'
{
  "name": "main",
  "target": "branch",
  "enforcement": "active",
  "conditions": { "ref_name": { "include": ["~DEFAULT_BRANCH"], "exclude": [] } },
  "bypass_actors": [
    { "actor_id": 5, "actor_type": "RepositoryRole", "bypass_mode": "pull_request" }
  ],
  "rules": [
    { "type": "deletion" },
    { "type": "non_fast_forward" },
    { "type": "pull_request", "parameters": {
        "required_approving_review_count": 1,
        "dismiss_stale_reviews_on_push": true,
        "require_code_owner_review": true,
        "require_last_push_approval": false,
        "required_review_thread_resolution": false,
        "allowed_merge_methods": ["squash"] } },
    { "type": "required_status_checks", "parameters": {
        "strict_required_status_checks_policy": false,
        "required_status_checks": [ { "context": "Build and test" } ] } }
  ]
}
JSON
)
existing=$(gh api "repos/$repo/rulesets" --jq '.[] | select(.name == "main") | .id')
if [[ -n "$existing" ]]; then
  gh api -X PUT "repos/$repo/rulesets/$existing" --input - <<< "$ruleset" >/dev/null
else
  gh api -X POST "repos/$repo/rulesets" --input - <<< "$ruleset" >/dev/null
fi

echo "Done. Still manual (see docs/factory.md): install the Claude GitHub App, add the CLAUDE_CODE_OAUTH_TOKEN secret."
