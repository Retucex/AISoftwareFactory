## Why

Where a team has an issue tracker, it owns status and the factory's task is a private working copy that links the issue ([decision-1](../../../backlog/decisions/decision-1%20-%20Team-issue-tracker-is-the-system-of-record-when-it-exists.md)). Nothing builds that yet: `factory register` writes a Backlog.md tracker doc for every repo, so the skills look for a team's issues on the workspace's board, and no bridge reads an issue's live state. GitHub Issues goes first; Azure DevOps, Jira and GitLab (TASK-75 to TASK-77) start from what it settles.

## What Changes

Decisions: decision-1.

- **A read contract for bridges.** `factory issue <url>` prints one JSON object for an issue or pull request, in the same fields for every tool (`docs/bridges.md`). It only reads. The URL says which bridge reads it.
- **The GitHub bridge.** A class in the CLI, like every bridge (the toolkit's own code is C#). It reads through `gh`, with the login the person already has. It accepts `github.com`, and one other host when `GH_HOST` names it: `gh` contacts whatever host a URL names.
- **A tracker per repo.** `factory register --tracker <tool>` says who owns status: `backlog` (the default) or a tool with a tracker template, so register and refresh need no code for a new tool; its bridge does. The repo doc records it as `tracker:`, with the project that holds the issues as `tracker_project:` (from `origin`, or `--tracker-project` when the issues live elsewhere, as for a fork).
- **Not at `full`.** There the repo's own board owns status (decision-1), so register refuses another tracker.
- **The GitHub tracker doc.** `templates/agents/issue-tracker-github.md` gives the skills the `gh` command for each operation, keeps the working copy on the workspace's board, and has the pull request close the issue with a closing keyword.
- **Refresh renders the tracker the repo doc names**, so it never replaces a GitHub doc with the Backlog.md one.

## Capabilities

### New Capabilities

- `bridges`: read an issue or pull request of a team's tracker by its URL, in fields that do not depend on the tool.

### Modified Capabilities

- `register`: chooses the tracker and writes its doc.
- `refresh`: renders the tracker doc the repo doc names.

## Impact

- Code: `groma:registercommand`, `groma:rendered`, `groma:repos`; new `IssueCommand` and `Trackers/`.
- Docs: conventions §2.6 and §4 (two new repo keys), workflow §3, user guide §3, new `docs/bridges.md`, `GLOSSARY.md` (Bridge), the `factory-register` skill.
- Testing: `factory issue` against a fake `gh`, and register and refresh, end to end in xUnit. No test uses the network.
- Out of scope: writing to a tracker from the factory CLI, showing an issue's live state in `factory links` and `factory view`, and changing the tracker of a registered repo with a command.
