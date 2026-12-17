## Why

groma.md is pinned, installed and read by `factory links` and `factory view`, but nothing in the factory creates, fills, refreshes or uses a map. `docs/workflow.md` says `factory register` sets up groma, runs `groma scanner discover` and adds the scanners at the lockfile's versions; in fact register only adds `.groma` to the repo's `.git/info/exclude`. The trial in [org architecture](../../../knowledge/research/org-architecture.md) §6 stopped at an empty map: TASK-6.4 could not add a scanner that the lockfile did not pin, and TASK-22 has since pinned them. Without maps, `groma:` references in tasks point at nothing, design has no architecture to link to, and the landscape skill (TASK-82) has nothing to roll up.

## What Changes

Decisions: decision-15, decision-16.

- **Register sets up the map.** At every footprint, when groma is installed, `factory register` creates the repo's map, adds the scanners `groma scanner discover` recommends at exactly the lockfile's versions (`groma plugin add <npm>@<version>`), and runs the first `groma scan`, passing on any scanner's error. At `none` the map lives in `targets/<repo>/groma/`, reached through a `.groma` symlink in the repo that `.git/info/exclude` lists; register removes the `AGENTS.md` that `groma init` writes, so the repo still shows no change. At `specs` and `full` the map is `groma/` in the repo. When groma is not installed, register says so and skips the map; a later `factory map` sets it up.
- **`factory map [<repo>]`** sets up a registered repo's map when it has none, keeps its scanners at the lockfile's versions (before the scan and again after it, as groma can move them), and rescans it. The repo is named by its id or by its checkout's path. A repo doc holds no local path (paths differ per machine), so register records each checkout in a machine-local list beside the machine's workspaces list, and a path given to `factory map` records it too. With no repo it does this for every registered repo whose checkout is recorded.
- **A workspace with code has its own map** (decision-16). `factory map .` at a workspace's root sets up `groma/` there, as for a repo, when `groma scanner discover` recommends a scanner; a workspace with no code gets no map and no warning. `factory map` with no repo rescans it too. This toolkit, which holds the factory CLI, is the first.
- **Index reports map health.** For each registered repo it can reach, `factory index` warns when the repo has no map and when a scanner in the map is not at the lockfile's version. These are warnings, not `--check` failures. They live in `index`, not `doctor`, because a map is workspace content, and workflow §4 puts content checks in index.
- **View hands off to groma.** In `factory view`, `g` suspends the view and runs `groma view` full screen in the map of the selected groma element (or, on another item, the map of its repo). groma's terminal map takes no element to open on (`groma view <id>` prints the element's Markdown and exits), so the person finds the element in it. In `targets/<repo>/` groma finds no source and shows the saved map without scanning. Quitting groma returns to the view, on the same item and link, read again.
- **Agents use the map.** The workspace `CLAUDE.md` template says: query a repo's architecture with `groma view <id> --plain` before reading its code wholesale; name the elements a task touches as `groma:` references; link the elements an OpenSpec `design.md` changes; run `factory map <repo>` after a slice that changes the repo's structure merges. A brownfield registration ends with a scanned map.

> [!note] Settled by the trial (TASK-105, [hands-on checks](../../../knowledge/research/tool-hands-on-checks.md))
> - **A map records no scan point.** No committed file holds the commit or date of the last scan, so the staleness warning is dropped from index; `factory map` after a structural slice (the agent instructions) is the refresh.
> - **`groma view <id> --plain` writes nothing**, so `factory links` and `factory view` stay read-only. Full-screen `groma view` does scan, so `g` in the view rescans the map it opens.
> - **Scanner versions drift.** After each scan, a detached `groma scanner refresh` moved `@groma/scanner-csharp` from the pinned 0.2.3 to 0.2.4. Register and `factory map` set groma's `automaticUpdates` to `false` in the map's `config.json`, the one write to a tool's file (decision-15), and still set any drifted scanner back.
> - **A scanner can fail on one file and produce nothing**, while `groma scan` exits 0. Register and `factory map` pass the scanner's message on.

> [!question] Guess
> That removing the `AGENTS.md` `groma init` writes is safe when the repo already tracks an `AGENTS.md` (groma presumably appends a block to it). Register restores the tracked file's content in that case; the register slice tests it before it ships.

## Capabilities

### New Capabilities

- `map`: `factory map [<repo>]` sets up, pins and rescans a registered repo's groma map, or the workspace's own.

### Modified Capabilities

- `register`: sets up the map at every footprint, keeping zero footprint at `none`.
- `index`: warns about a repo with no map and scanners off the lockfile.
- `view`: `g` hands off to `groma view` and returns.
- `init`: the workspace instructions say how agents use and refresh maps.

## Impact

- Code: `RegisterCommand.cs` (map setup), a new `MapCommand.cs` sharing the setup with register, `IndexCommand.cs` (map warnings), `Tui/ViewApp.cs` (suspend, run, resume), and a small groma module that reads the lockfile's `scanners` section and runs groma's commands. All of it in the C# CLI, added to the dispatcher's `ported` list.
- Templates and docs: `templates/workspace/CLAUDE.md`, `docs/workflow.md` (register, and when to refresh a map), `docs/conventions.md` §263 (the trial's state), `docs/user-guide.md` (`factory map`, `g` in the view, the index warnings), org-architecture §6. Existing workspaces get the template text through `factory refresh`.
- Testing: end-to-end tests on a fixture repo with a stub `groma` on PATH that records its calls (register at each footprint, `git status` clean at `none`, scanners added at the lockfile's versions, groma missing). Index warnings from fixture maps. The view's hand-off is tested through its command builder and resume path; the suspend itself is checked by hand once. One real run on TeensyPilot (a factory test, no hardware) before the change is archived.
- Out of scope: hosting groma's TUI inside a view panel (needs a terminal emulator; see the view's hand-off instead); a native map diagram or map browser in `factory view` (waits for a groma JSON output); the team and org landscape (TASK-82).
