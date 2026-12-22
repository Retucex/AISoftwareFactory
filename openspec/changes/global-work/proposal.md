## Why

Some work belongs to no product repo. A task with no repo label looks the same whether that was meant or the label was forgotten: the workspace lists it, and no repo mentions it. [The repo switch in the view](../../../knowledge/ideas/view-repo-switch.md) also needs to know which repo each item belongs to, and nothing says so for decisions ([the idea](../../../knowledge/ideas/global-work.md), settled with the owner on 2026-12-22).

## What Changes

Decisions: none.

- **One rule for what an item belongs to:** one or more registered repos, or none (global). A task says so with a label, a doc with `repos`, a decision with its title's `<repo>:` prefix, a change or spec by the store it is in.
- **The label `global`** is known to `factory index` and refused as a repo name. It does not combine with a repo label.
- **Unassigned tasks are reported.** An open task with neither label gets a warning that never fails `--check`, only on the board of a workspace with a registered repo. So this repo's own board, with no registered repo, gets none.
- **Accepted costs:** a doc with a forgotten repo, or a decision with a mistyped prefix, looks global. An explicit marker on docs was ruled out: it needs a new key and an edit to every doc.
- **Global changes** live in the workspace's own `openspec/`. A personal workspace has none until `/factory-promote` creates it for the first one.
- **Slices of a global change get the label.** `/factory-slice` adds `global` in a workspace with registered repos, and the workspace `CLAUDE.md` template asks for a repo's name or `global` on every task.
- **`factory next` in a repo counts ready global tasks** in its closing line, and `factory work` says when a task is global.

## Capabilities

### New Capabilities

- `item-ownership`: which registered repos a task, doc, decision, change or spec belongs to, or that it is global.

### Modified Capabilities

- `index`: knows the label, and reports unassigned tasks.
- `register`: refuses `global` as a name.
- `next`: counts ready global tasks in a repo.
- `work`: a global task's context.
- `factory-skills`: promoting and slicing a global change.

## Impact

- Code: `groma:indexcommand`, `groma:linkcheck`, `groma:registercommand`, `groma:nextcommand`, `groma:workgraph`, and the command `work-from-any-folder` adds.
- Docs: `docs/workflow.md` §4 (labels), `docs/conventions.md` §4 (`repos`) and §5, `docs/user-guide.md`, `templates/workspace/CLAUDE.md` (which must stay within the hook's output limit), `templates/agents/issue-tracker-*.md`, `skills/factory-promote`, `skills/factory-slice`.
- Order: builds on `work-from-any-folder`, which adds the spec `work` and the closing line of `next`. Archive it after that one.
- Testing: end to end through the commands, on a workspace with registered repos and one with none.
- Out of scope: loading global tasks' context in a session in a repo; the view, which is [a change of its own](../view-repo-switch/proposal.md).
