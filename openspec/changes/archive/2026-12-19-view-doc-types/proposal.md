## Why

`factory view` shows every knowledge doc the same way: ID, status and title in the list, and status and path in the heading. What matters differs by type: an idea's priority, the date a research note goes stale, a question's answer, a repo's footprint. That data is in the frontmatter, but the view drops it, so a person opens the file to see it. The list mixes all types, and the folder in each ID (`research/`) takes the width the name needs.

## What Changes

Decisions: none.

- **A list per type.** Each doc type with docs is a list of its own in the top bar, beside tasks and notices; the docs list goes. `1` to `9` open tasks, decisions, changes, specs, ideas, questions, research, retrospectives and notices, the same in every workspace; `t` / `T` step through the lists, which also reaches repos, systems, interfaces and unknown types.
- **Bars that wrap.** More lists make a longer top bar, so it and the key legend wrap on a narrow terminal instead of being cut off.
- **Columns per type.** In a type's list, the rows drop the folder from the ID and show that type's columns: priority and stage for ideas, priority for questions, the stale date for research, how many findings a retrospective has and how many lack a follow-up, footprint for repos, and kind and version for interfaces.
- **Heading per type.** A selected doc's heading shows its `description`, then the facts that suit its type, leaving out empty ones. A question's answer is among them. A research note past its `stale_after` is marked.
- **Types without columns.** `system` has only heading facts, because its status and title say the rest. A type added to the registry later gets a list the same way and shows its description and stage. Notices already have a list of their own.

Each type shows what a person looks for when scanning that type:

| Type | Why these |
|---|---|
| idea | What to take up next: its priority and how far it has come; once promoted, its change |
| question | What to answer first, and the answer without opening the doc |
| research | Whether its findings still hold: `stale_after`, and what replaced it |
| retrospective | Whether anything is left to settle: findings without a follow-up |
| repo | How the factory may work there: footprint, store, AI disclosure |
| system | Where it is and whose it is |
| interface | Who provides and uses it, and which version |

> [!note]
> TASK-142 first built this as a type filter inside one docs list. The owner asked for top-level lists instead on 2026-12-19 (TASK-157).

> [!question] Guess
> The owner has not confirmed the columns and facts each type shows, nor the number keys and `t` / `T` for the lists.

## Capabilities

### New Capabilities

### Modified Capabilities

- `view`: a list per doc type, bars that wrap, and list columns and a heading that depend on the doc's type.

## Impact

- Code: the doc's frontmatter in the join (`groma:workgraph`, `groma:workloader`), a table of what each type shows, `groma:viewmodel`, `groma:viewapp`.
- Docs: `docs/user-guide.md` (The work view).
- Testing: unit tests on the view model, the agreed seam for the view; the screen is checked by running it in a terminal.
- Out of scope: reordering a doc's text, editing docs from the view, and sorting by a type's own facts.
