# Bridges

A bridge reads one team tracker for the factory. Everything specific to a tool is in its bridge, a class in the factory CLI (`tools/factory/Factory.Cli/Trackers/`), and in its tracker template, `templates/agents/issue-tracker-<tool>.md`. The factory holds a link to each issue and no copy of its state ([conventions §2.6](conventions.md)).

## The read contract (version 1)

```sh
factory issue <url>
```

The URL says which bridge reads it. It prints one JSON object on one line and exits 0.

| Field | In | Values |
|---|---|---|
| `schemaVersion` | both | `1`; changes when a field is renamed or removed |
| `kind` | both | `issue`, `pull-request` |
| `url` | both | the item's own URL, which may differ from the one given |
| `title` | both | text |
| `state` | `issue` | `open`, `closed` |
| | `pull-request` | `open`, `merged`, `closed` (closed without merging) |
| `labels` | `issue` | list of label names |
| `review` | `pull-request` | `approved`, `changes-requested`, `required` (a review is still needed), `none` (none needed or given) |
| `issues` | `pull-request` | list of the URLs of the issues that merging it closes; may be empty for some seconds after the pull request opens, while the tool links them |

On failure it prints nothing on standard output, says why on standard error (`factory: issue: ...`, with the tool's own message when there is one) and exits 1.

A bridge:

- **only reads.** Agents write to the tracker with its own CLI, as its tracker doc says;
- uses the login the person's CLI already has, and asks for no credentials;
- checks the URL itself before it contacts anything, rebuilds it from the checked parts, and starts programs from `PATH`, without a shell;
- turns the tool's words into the contract's, and fails on a word it does not know rather than guessing;
- needs only the tool's CLI, and stops waiting for it after a minute.

## Adding a tool

1. A class in `Factory.Cli/Trackers/` that implements `IBridge`, added to the list in `IssueCommand`, with tests that run `factory issue` against a fake CLI. `GitHubBridge` and `IssueTests` are the example.
2. `templates/agents/issue-tracker-<tool>.md`, starting from the GitHub one. `factory register --tracker <tool>` and `factory refresh` accept the tool once this file exists.
3. The findings so far are in the toolkit repo's `knowledge/research/github-issues-trial.md`.

## Tools

| Tool | Needs | Reads |
|---|---|---|
| `github` | [gh](https://cli.github.com), logged in | `https://github.com/<owner>/<repo>/issues/<n>` and `.../pull/<n>`; the same on the host `GH_HOST` names, for GitHub Enterprise |
