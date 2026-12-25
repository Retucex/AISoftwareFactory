## Why

In the task list of `factory view`, `l` and `L` step through the labels one at a time. On a board where every change adds a label, reaching the wanted one takes many presses, the order is only seen by passing through it, and two labels cannot be shown together without typing `label:` terms. Statuses already have a popup for this (`s`).

## What Changes

Decisions: none.

- **`l` opens a popup with a checkbox per label** of the tasks in the chosen repo, by name, with the labels filtered on now checked. `Space` or a click checks, `Enter` applies, `Esc` leaves the list as it was. It replaces stepping through labels.
- **One or more labels can be checked.** The list shows tasks that have any of them; none checked means any label.
- **`c` in the popup clears every check**, so `c` then `Enter` removes the label filter.
- **`L` outside the popup removes the label filter at once**, in place of stepping backwards.
- **The top bar names the labels chosen**, or `any`.

The owner confirmed that several labels match any of them, that `L` removes the filter, and that the choice applies on `Enter`.

## Capabilities

### New Capabilities

### Modified Capabilities

- `view`: a popup to choose the labels shown, in place of stepping through them.

## Impact

- Code: `groma:viewmodel`, `groma:viewapp`.
- Docs: `docs/user-guide.md` (The work view).
- Testing: model tests for which rows show, and tests that press keys in the real screen code with no terminal.
- Out of scope: labels on other kinds of item, remembering the choice between runs, and any change to typed `label:` terms.
