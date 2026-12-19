## Why

Each toolkit release takes about 300 MB in the factory data folder and nothing removes old ones: one machine held five, 1.5 GB, on 2026-12-19 ([machine-wide layout](../../../knowledge/research/machine-wide-layout.md)). Deleting them by hand is risky, because a workspace, the AI tool's settings or the launcher may still need one, and people's store clones sit in the same folder.

## What Changes

Decisions: decision-18.

- **`factory releases`** lists the installed toolkit releases, newest first: each one's version, its size, and what uses it. It changes nothing.
- **`factory releases --remove`** asks about each unused release, one at a time, and deletes those the person agrees to. It needs a terminal, and there is no option that answers yes for the person.
- **A release is in use** when any of these holds: a workspace on this machine names it (in `factory.yml` or its `CLAUDE.md`); it is this factory's own version or the release this binary runs from; this shell's `PATH` has it; the AI tool's user-level settings name its folder (hooks and skills); the launcher runs or names it; a link in the data folder points into it.
- **Only release folders count**: a real folder, not a link, named as a version, whose `toolkit/factory.lock.yml` names that same version. `stores/` and anything else in the data folder is never offered.
- **In doubt, nothing is offered.** When a listed workspace, the workspace list or the AI tool's settings cannot be read, the command names the problem and how to fix it, and removes nothing until it is fixed.
- **Removal renames first**, so a removal that stops halfway never leaves something that looks like an installed release. What uses the release is checked again after the person's yes.

## Capabilities

### New Capabilities

- `releases`: list the installed toolkit releases and remove unused ones.

### Modified Capabilities

## Impact

- Code: a new command and a class that finds releases and their users; `groma:adaptercommand` gives the strings in its settings files, so what is specific to Claude Code stays there.
- Docs: `docs/user-guide.md`, `docs/distribution.md`.
- Testing: end-to-end tests of the binary with stand-in releases in a temporary folder; the questions are answered in a pseudo-terminal.
- Out of scope: macOS and Windows (TASK-41); removing store clones; a shell profile that names a release's folder, unless its line is on the `PATH` of the shell that runs the command.
