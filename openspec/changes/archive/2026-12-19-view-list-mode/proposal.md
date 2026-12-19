## Why

`factory view` always splits the screen: the list gets 45% of the width, so long titles are cut off, and the detail pane gets the rest even when a person only wants to scan the list.

## What Changes

Decisions: none.

- **List-only mode.** The detail pane is gone and the list takes the full width. `Enter` opens the selected item in a popup over most of the screen, with what the detail pane shows: heading, links and text. `Esc` closes it, back to the list.
- **Switching.** `v` switches between the two modes at any time, keeping the selection. `factory view --list` starts in list-only mode. Two panes stay the default, and the view does not remember the mode between runs.
- **In the popup**, following a link shows the linked item in the popup and `Backspace` goes back, as in the detail pane. The list's selection follows, so `Esc` lands on the item the popup last showed. Updates (`e`) and groma's map (`g`) work on that item; coming back from groma reopens the popup. A key that changes the list (a kind, a filter, a sort) closes the popup first.

> [!question] Guess
> The owner has not confirmed: the popup showing what the detail pane shows; `v` and `--list`; two panes as the default; not remembering the mode (it would need a settings file, which the view has none of); and `Esc` landing on the item last shown rather than the one first opened.

## Capabilities

### New Capabilities

### Modified Capabilities

- `view`: a list-only mode with a popup, beside the two-pane layout.

## Impact

- Code: `groma:viewapp`, `groma:viewcommand` (`--list`), the `Usage` text.
- Docs: `docs/user-guide.md` (The work view).
- Testing: tests run the real screen code in a Terminal.Gui application with no terminal (`ViewApp.Screen`, a new seam), press keys and read the screen. The published binary is also driven in a terminal.
- Out of scope: remembering the mode, and resizing the panes.
