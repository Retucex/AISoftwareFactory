## Why

Most tasks on a board that has been used for a while are Done, so the open work in `factory view` is buried among finished tasks. The status filter (`s` / `S`) shows any status or exactly one, so seeing everything but Done means typing `-status:done` each time the view starts.

## What Changes

Decisions: none.

- **Done tasks are hidden at the start.** The done status is the last one in the board's `statuses`, as `factory index --review` reads it. Only the task list hides anything; the other lists, and `0` (all), start with every status shown.
- **`s` opens a popup with a checkbox per status** of the list. `Space` checks, `Enter` applies, `Esc` leaves the list as it was. Any combination works, also none. It replaces stepping through one status at a time. Each list keeps its choice until the view quits.
- **`S` shows every status**, and pressed again hides those the list starts without.
- **`c` puts the list back as it starts**, so done tasks are hidden again.
- **A typed `status:` term takes over from the checkboxes**, so `status:done` lists done tasks while Done is unchecked. Words and `-status:` narrow what the checkboxes show.
- **Following a link to a hidden item** checks that item's status and leaves the rest. `Backspace` brings back the choice from before.
- **A selected item that leaves the list** (a task just set to Done) hands the selection to the one that takes its place, not to the first row.

> [!question] Guess
> The owner asked for done tasks hidden by default and for the popup. Not confirmed: the other lists and `0` starting whole; applying on `Enter` rather than at each check; what `S` and `c` do; a typed `status:` taking over; and not remembering the choice between runs (the view has no settings file).

## Capabilities

### New Capabilities

### Modified Capabilities

- `view`: done tasks hidden at the start, and a popup to choose the statuses shown.

## Impact

- Code: `groma:viewmodel`, `groma:viewapp`.
- Docs: `docs/user-guide.md` (The work view).
- Testing: model tests for which rows show, and tests that press keys in the real screen code with no terminal. The published binary is also driven in a terminal.
- Out of scope: remembering the choice, and a popup for labels.
