## Why

Nothing puts `factory` on `PATH`: each shell needs an `eval` line that names a release folder. The Claude Code hooks and each workspace's `CLAUDE.md` name one too. Every upgrade leaves those paths behind until someone rewrites them ([machine-wide layout](../../../knowledge/research/machine-wide-layout.md)).

## What Changes

Decisions: decision-18.

- **A launcher, `~/.local/bin/factory`.** `factory install` writes it. It runs the release the nearest `factory.yml` names, else the newest installed. When the named release is not installed, it says how to install it. It covers `factory` only; `backlog`, `openspec` and `groma` still come from `factory env`, whose line no longer names a version: `eval "$(factory env)"`.
- **Hooks run the newest installed release.** They serve every repo on the machine, so they do not follow one workspace's version, as they do not today.
- **`factory path [<file>]`** prints where a file of the running toolkit is. The workspace `CLAUDE.md` names the toolkit's docs and templates this way, and drops the version number, so an upgrade no longer changes it.
- **The adapter's hooks name the launcher** when it is there. The skills are still registered from a release's folder, so the adapter still runs again after an upgrade.
- **Doctor checks the launcher**: that it is there, is current, and that its folder is on `PATH`.

## Capabilities

### New Capabilities

### Modified Capabilities

- `install`: writes the launcher; `factory path`.
- `doctor`: checks the launcher, its folder on `PATH`, and what the hooks run.
- `hook`: the hooks run through the launcher.
- `init`: the workspace `CLAUDE.md` names no release folder.

## Impact

- Code: `groma:installcommand`, `groma:doctorcommand`, `groma:adaptercommand`, `groma:initcommand`, `groma:rendered`, a new launcher class with its script, and a new `path` command.
- Templates: `templates/workspace/CLAUDE.md`. Existing workspaces get the new text from `factory refresh`.
- Docs: `docs/user-guide.md`, `docs/distribution.md`, the Claude Code adapter's README.
- Benchmarks: the agent may run the new `eval "$(factory env)"` line.
- Testing: end-to-end tests with stand-in releases and the real script under `/bin/sh`.
- Out of scope: macOS and Windows (TASK-41), where the hooks keep the release's path; removing old releases (TASK-167).
