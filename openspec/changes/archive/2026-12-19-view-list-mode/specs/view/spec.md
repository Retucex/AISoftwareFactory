## ADDED Requirements

### Requirement: Two view modes
`factory view` SHALL have a two-pane mode (the list, and the selected item's heading, links and text beside it) and a list-only mode (the list at full width). It SHALL start in two-pane mode, or in list-only mode with `--list`. `v` SHALL switch between them and keep the selection.

#### Scenario: Switch to list only
- **WHEN** a person presses `v` in two-pane mode with TASK-7 selected
- **THEN** the list takes the full width and TASK-7 is still selected

#### Scenario: Start in list only
- **WHEN** a person runs `factory view --list`
- **THEN** the view opens with the list at full width

### Requirement: Item popup
In list-only mode, `Enter` on an item SHALL open a popup over most of the screen with the item's heading, links and text. `Esc` SHALL close it without asking to quit, leaving the item it last showed selected in the list. Following a link in the popup SHALL show the linked item in the popup, and `Backspace` SHALL go back to the item before.

#### Scenario: Open and close
- **WHEN** a person presses `Enter` on TASK-7 and then `Esc`
- **THEN** the popup shows TASK-7, then closes, and the list has TASK-7 selected

#### Scenario: Follow a link
- **WHEN** the popup shows TASK-7 and a person follows its link to TASK-9
- **THEN** the popup shows TASK-9, and `Backspace` shows TASK-7 again

#### Scenario: Change the list from the popup
- **WHEN** the popup is open and a person presses a key that lists another kind, filters or sorts
- **THEN** the popup closes and the list changes

#### Scenario: Item gone
- **WHEN** the popup is open and the workspace is read again without the item it shows
- **THEN** the popup closes
