## Why

When the toolkit version a checkout or workspace names is not installed (a version bump on main, or a new machine), `factory view`, `links`, `relink` and `index` say `backlog is not on PATH (run eval "$(factory env)")`. That advice cannot work: the commands already look on `PATH` and then in the release folder, so they reach the message only when the tool is in neither, and `factory env` then puts a folder that does not exist on `PATH`, with exit code 0 and no warning. Found on 2026-12-20: release 0.4.0 was installed, the checkout was at 0.5.0, and `tools/factory/factory install` was the whole fix (TASK-171).

## What Changes

Decisions: none.

- **One message for a missing tool.** When `backlog` or `openspec` is neither on `PATH` nor in the release, the command names the cause and the fix: the toolkit version that is not installed and an install command that works as printed (the running toolkit's own `tools/factory/factory install`, by full path, so it works where no bare `factory` is on `PATH`). When the release is installed but the tool is missing from it, it names that tool and the same command, which repairs the release.
- **Everywhere it was.** `view`, `links` and `relink` fail with it; `index` gives it as a warning and still finishes its other checks.
- **`factory env` fails on a missing release.** It prints the message on stderr, nothing on stdout, and exits non-zero, so `eval "$(factory env)"` changes nothing and the shell shows why. With the release installed its output is unchanged.
- **No eval line needed.** The user guide says that `factory` finds its tools without `factory env`, which only a person typing `backlog`, `openspec` or `groma` needs.

## Capabilities

### Modified Capabilities

- `install`: `factory env` fails when the release is missing, and commands that need a pinned tool name the install command when it is missing.

## Impact

- Code: `LinkCheck.Find` and its callers in `Backlog/LinkCheck.cs`, `Work/WorkLoader.cs`, `Work/ItemContent.cs`, `Commands/ViewCommand.cs`, `Commands/RelinkCommand.cs`, `Commands/EnvCommand.cs` (`groma:linkcheck`, `groma:envcommand`, `groma:workloader`).
- Docs: the user guide's install section.
- Testing: end-to-end tests with `FACTORY_HOME` pointing at an empty folder and a `PATH` without the tools, for `view`, `links`, `relink`, `index` and `env`; one with a release that lacks one tool; one with the release installed and no `factory env`.
- Slices: TASK-171, one slice.
- Out of scope: installing the release automatically; `groma`, which is optional and has its own messages.
