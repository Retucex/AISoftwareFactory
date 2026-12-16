## Why

A decision and the OpenSpec change that builds it should name each other: the decision's Related list holds `change:<name>` (docs/conventions.md §5.1), so `factory links` and `factory view` join them. Nothing checks this. decision-14 was recorded and its change proposed with no Related list at all, and it was caught only by hand. A Related entry with a typo (`change:refrenced-stores`) is shown quietly as a reference, so a broken link looks like a deliberate one.

## What Changes

Decisions: none. This change follows the Related list convention (conventions §5.1) and adds a fixed form for the proposal's side.

- **A fixed form for the proposal side.** A proposal names the decisions it builds on a `Decisions:` line, the first line of its What Changes section (`Decisions: decision-14, decision-15`, or `Decisions: none`). A decision mentioned anywhere else in the proposal is background, and is not checked.
- **`factory index` checks both sides agree**, for each active and archived change in each store it reads:
  - a decision on a change's `Decisions:` line whose Related list does not name `change:<name>`;
  - a decision whose Related list names `change:<name>` when that change's `Decisions:` line does not name the decision;
  - a `Decisions:` line naming a decision that does not exist.
- **`factory index` checks Related entries resolve.** A bullet whose item looks like an id (`TASK-<n>`, `decision-<n>`, `change:<name>`, `spec:<id>`, or a `knowledge/` path) and names nothing in the workspace is reported. Free text, URLs, repo names and `groma:` references stay unchecked.
- All of these are warnings, and failures under `--check`, like the label checks.
- **Instructions.** The workspace `CLAUDE.md` template, and the toolkit's own `CLAUDE.md`, tell the agent that a proposal starts What Changes with its `Decisions:` line, and that a decision a change builds gets `change:<name>` in its Related list. workflow.md §2 step 3 and conventions §5.1 say the same.

> [!question] Guess
> A proposal with no `Decisions:` line is not reported, so existing proposals stay quiet until they are next edited. Whether a missing line should itself warn is left to the review mode (change `link-review`).

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `index`: checks decisions and changes name each other, and that Related entries resolve.
- `init`: the workspace instructions carry the `Decisions:` line and the Related link.

## Impact

- Code: `tools/factory/Factory.Cli/Backlog/LinkCheck.cs` (or a sibling it calls), reusing the Related list reader `factory links` already has; `IndexCommand.cs`.
- Templates and docs: `templates/workspace/CLAUDE.md`, the toolkit `CLAUDE.md`, workflow.md §2, conventions.md §5.1, user-guide.md (what index checks). Existing workspaces get the template text through `factory refresh`. The toolkit's own `referenced-stores` proposal gets its `Decisions:` line.
- Testing: unit tests on the pure check (decisions, proposals and items in, messages out), as for `LinkCheck.Check`; an end-to-end `factory index` test on a fixture with a one-sided link and a dangling Related entry. Agent text follows conventions §7.
- Out of scope: finding links that may be missing where neither side names the other (change `link-review`).
