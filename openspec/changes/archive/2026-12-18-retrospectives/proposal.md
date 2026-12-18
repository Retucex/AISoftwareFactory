## Why

Retrospectives pay off: the first one ([notices session](../../../../knowledge/retros/2026-12-17-notices-session.md)) produced decision-17 and nine tasks. But the factory has no format and no step for them. Workflow §1 sends lessons to "findings docs", which nothing defines; the three written so far are research notes, whose status and staleness rules don't fit a look back. Writing one rests on the agent remembering how, and nothing checks that each finding got a follow-up.

Idea and grilling: [knowledge/ideas/retrospectives.md](../../../../knowledge/ideas/retrospectives.md).

## What Changes

Decisions: none.

- **A `retrospective` doc type** in `knowledge/retros/<date>-<topic>.md`, from a new `templates/retrospective.md`: a one-line scope under the title, a **Findings** table (`#`, step, gap, evidence, workaround) and **Follow-ups**, one bullet per finding (`- F1: TASK-n`, `decision-n`, or `no action: <why>`). Status `open` or `closed`, no `stale_after`. `knowledge/index.md` gets a Retrospectives table.
- **Index checks follow-ups.** It fails on a finding with no follow-up and on a follow-up ID that names nothing. It warns, without failing, when an `open` retrospective is settled (every finding has a follow-up that exists) that it looks closed. Whether follow-up tasks are Done does not matter.
- **`/factory-retro`**, the first skill of the factory's own. Started on request only, model-invocable, never automatic or suggested. It runs in the session it reviews, transcript first. It keeps a finding only if it would recur or the owner was not told, and only findings the workspace can act on (toolkit findings outside the toolkit's workspace are left out, at most named in chat). It writes the doc freeform, creates each follow-up through `backlog` after the owner's yes, referencing the retrospective from each task, and ends in `factory index`. It also asks whether the session saved agent memory that other sessions need, and proposes moving it into the workspace's files (from [TASK-144](../../../../backlog/tasks/task-144%20-%20Identify-which-agent-memories-should-move-into-the-factory.md)). It follows decision-17 (CLI first, freeform allowed, ends in the checks); no new `factory` command.
- **Docs.** `GLOSSARY.md` (*Retrospective*, *Finding*: added at grilling), `docs/conventions.md` (registry: the type, its statuses and folder), `docs/workflow.md` (§1: retrospectives replace "findings docs"; §8 and §9 list `/factory-retro`), `docs/user-guide.md`.
- **Migration.** The notices retrospective moves to `knowledge/retros/2026-12-17-notices-session.md` in the new shape, with its citations updated. The TeensyPilot research notes stay research.

## Capabilities

### New Capabilities

- `retrospectives`: the retrospective doc and the `/factory-retro` skill.

### Modified Capabilities

- `index`: checks retrospectives' follow-ups and warns on settled open ones.

## Impact

- Code: `groma:registry` (the type, statuses, folder, index section), `groma:doccheck`, `groma:indexrender`, `groma:indexcommand` (the follow-up checks, reusing the Related-entry resolution). Run `tools/factory/factory map .` after adding files.
- Skill: `/factory-retro` needs the factory's own skills to ship in the release and be installed by the adapters, which the factory-skills change builds (TASK-135). Its slice depends on it.
- Templates and docs: `templates/retrospective.md` and the docs listed above.
- Testing: end-to-end index tests on fixture workspaces (missing follow-up fails, broken ID fails, settled open warns, closed passes). The skill is checked by a smoke run on a fixture session; no bench gate (decision-17).
- Out of scope: a route for toolkit findings from other workspaces to the toolkit; suggesting or starting retrospectives; a `factory retro` command.
