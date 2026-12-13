# The factory

Changes reach `main` through a fixed flow. An agent implements an issue, a separate agent reviews
the pull request, and the maintainer approves and merges. Merging deploys (the deploy job is added
in its own issue).

```
issue ──(owner adds agent:plan)──▶ plan comment ──(owner relabels agent:ready)──┐
issue ──(owner adds agent:ready)────────────────────────────────────────────────┴▶ implementer
                                                                                        │
                                              PR on agent/<issue>-<slug>, "Closes #n"   ▼
                         ┌──────────────────────────────────────────────────── CI + reviewer
                         │                                                        │
                 review:changes ──▶ fix job pushes ──▶ reviewed again       review:passed
                 (at most 2 rounds, then human:review)                            │
                                                                                  ▼
                                                     human:review: maintainer approves and merges
                                                     or comments + agent:fix ──▶ fixer pushes ──▶ reviewed again
```

## Labels

| Label | Set by | Meaning |
|---|---|---|
| `agent:plan` | Owner, on an issue | The agent posts an implementation plan and changes nothing |
| `agent:ready` | Owner, on an issue | The agent implements the issue and opens a pull request |
| `agent:fix` | Owner, on an `agent/*` PR | The agent addresses your comments posted since the last commit |
| `agent:working` | Workflow | An agent run is in progress on this issue or PR |
| `review:changes` | Workflow | The reviewer found blocking issues |
| `review:passed` | Workflow | The reviewer found no blocking issues |
| `human:review` | Workflow | Waiting for the maintainer |
| `feature`, `bug`, `chore` | Issue templates | Kind of change |
| `standards` | Anyone | The issue changes the coding standards |

Only a label that the **maintainer** adds starts an agent: the account named in the
`FACTORY_MAINTAINER` Actions variable, set on the organization so every repository shares it. If the
variable is missing, nothing starts. Anyone else's label, and any issue text or comment, starts
nothing. The maintainer is also the account whose comments `agent:fix` reads, and the reviewer the
PR is assigned to.

## Workflows

| Workflow | Trigger | What it does |
|---|---|---|
| [ci.yml](../.github/workflows/ci.yml) | Every PR and push to `main` | Format check, Release build, all tests. The required check is `Build and test` |
| [agent-implement.yml](../.github/workflows/agent-implement.yml) | `agent:plan` or `agent:ready` added to an issue | Plans or implements the issue |
| [agent-fix.yml](../.github/workflows/agent-fix.yml) | `agent:fix` added to an `agent/*` PR | Collects your comments since the last commit with [collect-pr-feedback.sh](../scripts/collect-pr-feedback.sh), plus the reviewer's findings, and fixes what you asked |
| [agent-review.yml](../.github/workflows/agent-review.yml) | A non-draft PR from a branch in this repo is opened or updated | Reviews against [review-checklist.md](standards/review-checklist.md). If it requests changes on an `agent/*` branch, the fix job addresses them |

All three agents use the
[Claude Code GitHub Action](https://github.com/anthropics/claude-code-action), pinned to a commit.
Each agent has an explicit allow-list of tools:

- **Implementer and fixer:** read and edit files; run `dotnet` restore, build, test, format, new,
  add and list; git status, diff, log, add, commit and push; plus the `gh` commands they need.
  They can't merge or approve, and they can't edit `.github/workflows/`.
- **Reviewer:** read files, read the PR and issue, and post comments. It can't change code or run
  the build.

Claude's `git push` can update only its own branch, and the ruleset blocks direct pushes to `main`.

### Writing a good issue

The agent can do only what the issue makes clear. Use the templates, and:

- Keep it to one pull request's worth of work. Split anything bigger into several issues.
- Write acceptance criteria as checkable statements. Each one becomes a test.
- Say what's out of scope.
- Use `agent:plan` for anything that isn't obvious, read the plan, and answer its questions in a
  comment before relabelling `agent:ready`.

### Asking for changes on an agent PR

1. Leave your feedback on the PR: inline comments, a review, or a PR comment. A short comment like
   "fix" on one of the reviewer's inline findings means "apply that finding".
2. Add `agent:fix`. The fixer reads every comment of yours since the PR's latest commit, makes those
   changes, pushes, and posts what it did. The push starts CI and a new review.

If there are no new comments from you, it asks for them and stops.

The push starts a new review like any other. The two-round limit counts the reviewer's
"Changes requested" verdicts on the PR, including ones that follow an `agent:fix` push. Both fixers
share one queue per PR, so they never push to the same branch at the same time. If one is already
queued, the newer request replaces it.

`@claude` mentions are handled by the Claude GitHub App itself, in a cloud session outside GitHub
Actions. They work, but without the factory's tool limits and prompts. Use `agent:fix` instead.

### When it goes wrong

- **A fixer finished without pushing or commenting:** the run fails with "The fixer pushed no commit
  and posted no comment", and the PR gets a link to the run. Read the agent's log in that run.
- **A label on an older PR starts nothing:** PR workflows run from the PR's test-merge commit, which
  GitHub only rebuilds when something happens on the PR. After a workflow change lands on `main`, close
  and reopen the PR (this doesn't touch its branch), then add the label again.

- **The agent asks a question instead of opening a PR:** answer in a comment and add `agent:ready`
  again.
- **The run fails:** the workflow comments on the issue with a link to the run. Fix the cause, then
  add the label again.
- **Two fix rounds didn't settle the review:** the PR gets `human:review` with the open findings.
  Push a fix yourself, or say what to do in a comment and add `agent:fix`.
- **The verdict is missing:** the PR gets `human:review` and a link to the run.

## Setting up a repository

1. Create the repository, push, and run `scripts/setup-github.sh`. It sets:
   - the labels
   - squash-only merges, with the PR title as the commit message
   - a read-only default workflow token, with workflows unable to approve PRs
   - approval required before outside contributors' workflows run
   - secret scanning and push protection, Dependabot alerts and security updates
   - the `main` ruleset: PR required, one approval from a code owner, `Build and test` must pass,
     no force pushes or deletion. The owner can bypass it to merge their own PRs, since GitHub
     doesn't let an author approve their own PR.
2. Install the [Claude GitHub App](https://github.com/apps/claude) on the repository. The agents'
   pushes and pull requests go through it, which is why they trigger CI.
3. Create a token from your Claude subscription and store it as a secret. Only the maintainer does
   this; agents never handle the value:
   ```bash
   claude setup-token
   gh secret set CLAUDE_CODE_OAUTH_TOKEN
   ```
   `gh secret set` prompts for the value, so it never lands in your shell history.
4. Name the maintainer, once for the whole organization:
   ```bash
   gh variable set FACTORY_MAINTAINER --org swilleylabs --visibility all --body <your-login>
   ```

Agent runs use your Claude plan's usage limits.
