## Why

groma.md can show Backlog.md tasks on the map, pinned to the components they touch, through a bundled work source with the id `backlog`. A map reads tasks only when its `config.json` lists that work source. `groma init` leaves `workSources` empty, and `factory map` and `factory register` add only scanners, so no map the factory sets up shows tasks. The toolkit's own map had this gap until it was fixed by hand (`groma plugin add backlog`, commit af8f2e7).

Even with the work source listed, groma pins a task only through its modified-file list, or through references that are exact element IDs or repository-relative source paths (`groma agent-instructions backlog`). No task on this board records modified files. Our `groma:<element-id>` references are, to groma, context: they link nothing. So the instructions agents follow also have to change.

## What Changes

Decisions: none.

- **`factory map` adds the work source where the board shares the map's repo.** When it sets up a map, and when it refreshes one that lacks it, `factory map` (and `factory register`, which shares the setup) runs `groma plugin add backlog` for the workspace's own map (decision-16) and for a repo at footprint `full`, whose board lives in the repo. At `none` and `specs` the board lives in the workspace, which groma cannot read from the product repo, so the map gets no work source. Adding it to a map that already exists says so in the output.
- **Agents record what they change.** The workspace `CLAUDE.md` tells agents, while working a task in a repo whose map has the work source, to record each changed file with `backlog task edit <id> --modified-file <path>` (keeping the earlier entries), as groma's Backlog guide says. `groma:` references stay as the conventions' "Task to groma element" defines them, for `factory links`.
- **Docs.** `docs/user-guide.md` says where tasks appear on maps. `docs/conventions.md` ("Task to groma element") drops "groma itself never learns about tasks" and says which tasks it does see.

> [!question] Guess
> That refreshing a map should add a missing work source. groma documents that removing Backlog.md from `config.json` stays effective, so a team that removed it on purpose would see it come back on each `factory map`. The alternative is to add it only at setup and have `factory index` warn when it is missing.

> [!question] Guess
> That `groma:` references should keep their prefix. For the workspace's own map and repos at `full`, a bare element ID would let groma link the task as well, but `factory links` and `factory index --review` read the prefix. Modified files give groma its links without touching the convention.

## Capabilities

### Modified Capabilities

- `map`: sets up and keeps the Backlog.md work source where the board shares the map's repo.
- `init`: the workspace instructions say to record changed files on the task.

## Impact

- Code: `GromaMap.cs` (`SetUp` and `Refresh` take whether the board shares the repo), `MapCommand.cs` and `RegisterCommand.cs` (pass it: the workspace map and footprint `full`). `GromaMap.Scanners` already parses `groma plugin list`; it also reads `workSource` lines.
- Templates and docs: `templates/workspace/CLAUDE.md` rule 14, this repo's `CLAUDE.md` (Map bullet), `docs/user-guide.md`, `docs/conventions.md` ("Task to groma element"). Existing workspaces get the template text through `factory refresh`.
- Testing: end-to-end tests with the stub `groma` on PATH: the call is made at `full` and for the workspace map, not at `none` or `specs`, and refresh adds a missing work source once.
- Out of scope: tasks on maps of repos at `none` and `specs` (needs groma to read a board in another repo; close to TASK-7); dropping the `groma:` prefix.
