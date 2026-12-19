# Bridges

A bridge reads one team tracker for the factory. Each tool has a folder, `bridges/<tool>/`, and everything specific to that tool is in it and in its tracker template, `templates/agents/issue-tracker-<tool>.md`. The factory holds a link to each issue and no copy of its state ([conventions §2.6](../docs/conventions.md)).

## The read contract (version 1)

```sh
node "$(factory path bridges/<tool>/read.mjs)" <url>
```

It prints one JSON object on one line and exits 0.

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
| `issues` | `pull-request` | list of the URLs of the issues that merging it closes |

On failure it prints nothing on standard output, says why on standard error (`bridge <tool>: ...`, with the tool's own message when there is one) and exits 1, or 2 when called without one URL.

A bridge:

- **only reads.** Agents write to the tracker with its own CLI, as its tracker doc says;
- uses the login the person's CLI already has, and asks for no credentials;
- checks the URL itself before it contacts anything, rebuilds it from the checked parts, and starts programs without a shell;
- turns the tool's words into the contract's, and fails on a word it does not know rather than guessing;
- needs only Node and the tool's CLI.

## Adding a tool

1. `bridges/<tool>/read.mjs`, with a `read.test.mjs` that runs it against a fake CLI (`bridges/github/` is the example). Run the tests with `node --test "bridges/**/*.test.mjs"`.
2. `templates/agents/issue-tracker-<tool>.md`, starting from the GitHub one. `factory register --tracker <tool>` and `factory refresh` accept the tool once this file exists.
3. The findings so far: [the GitHub Issues trial](../knowledge/research/github-issues-trial.md).

## Tools

| Tool | Needs | Reads |
|---|---|---|
| `github` | [gh](https://cli.github.com), logged in | `https://github.com/<owner>/<repo>/issues/<n>` and `.../pull/<n>`; the same on the host `GH_HOST` names, for GitHub Enterprise |
