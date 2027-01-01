## Why

Lists in `factory view` cut names to 24 characters however wide the terminal is. In a workspace with several repos the repo's name follows the item's (`attitude-control (teensypilot)`), so most specs and changes are cut beside an empty screen. The owner asked for widths that follow the content and the window (2027-01-01).

## What Changes

Decisions: none.

- **A column is as wide as its longest value** while the row fits the list. The fixed limits go away: 24 for names and a doc type's columns, 32 for a task's states elsewhere.
- **When the row does not fit, only the widest columns give way,** the title among them, and they share what is left evenly. Short columns stay whole. Kind, status and priority are never cut.
- **A task's ID has room for 24 characters** (the owner, 2027-01-01): 7 for the prefix, the hyphen and 16 digits. It never takes more. What other items show in that column, such as the names of specs, changes and docs, can be longer and is not cut below 24.
- **Widths follow the list's width:** they are worked out again when the terminal is resized and when `v` switches modes, with the selection and the scroll position kept.

## Capabilities

### New Capabilities

### Modified Capabilities

- `view`: how wide the lists' columns are.

## Impact

- Code: `groma:viewmodel`, `groma:viewapp`.
- Docs: `docs/user-guide.md` §6 (the work view).
- Testing: `ViewModel` tests for the widths, and `ViewApp` tests that resize the screen.
- Out of scope: showing an open change's new specs in the specs list; the share of the screen each of the two panes takes.
