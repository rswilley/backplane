# The factory

Backplane uses the swilleylabs agent factory, shared by every repository in the organization: an
agent implements a labelled issue, a separate agent reviews the pull request, and the maintainer
approves and merges. The flow, the labels, the organization settings and how to troubleshoot it are
in [swilleylabs/.github: docs/factory.md](https://github.com/swilleylabs/.github/blob/main/docs/factory.md).

What is specific to this repository:

| File | What it sets |
|---|---|
| [.github/workflows/factory.yml](../.github/workflows/factory.yml) | Calls the shared workflows, with the commands the agents run before they commit (`dotnet format`, `build`, `test`) and the tools they may use |
| [.github/actions/factory-setup](../.github/actions/factory-setup/action.yml) | Installs the .NET SDK and the Aspire CLI, for the agents and for CI |
| [.github/workflows/ci.yml](../.github/workflows/ci.yml) | CI. Its job is `Build and test`, the check the organization ruleset requires |
| [standards/review-checklist.md](standards/review-checklist.md) | What the reviewer agent checks |
| [.github/CODEOWNERS](../.github/CODEOWNERS) | The maintainer, whose approval the ruleset requires |

The issue and pull request templates are the organization defaults from swilleylabs/.github.
