## ADDED Requirements

### Requirement: Label popup
In the task list, `l` SHALL open a popup with a checkbox per label of the chosen repo's tasks, by name, checked for the labels filtered on now. `Space` SHALL check or uncheck, `c` SHALL uncheck all, `Enter` SHALL apply the choice, and `Esc` SHALL close the popup and leave the list as it was. With no label to choose, no popup SHALL open and the status line SHALL say why.

#### Scenario: Leave it
- **WHEN** a person checks a label and presses `Esc`
- **THEN** the list and its selection are as before

#### Scenario: Clear the selection
- **WHEN** the list is filtered on `cli` and a person presses `l`, `c` and `Enter`
- **THEN** the list holds tasks with any label or none

#### Scenario: Not the task list
- **WHEN** a person presses `l` in the specs list
- **THEN** no popup opens and the status line says only tasks have labels

### Requirement: Label filter
With labels chosen, the task list SHALL show only tasks that have at least one of them and that the other filters let through; with none chosen, labels SHALL hide nothing. The top bar SHALL name the chosen labels, or `any`. The selected item SHALL stay selected when it is still shown, and the choice SHALL last until the view quits. `L` SHALL remove the label filter.

#### Scenario: Two labels
- **WHEN** a person checks `cli` and `docs` and presses `Enter`
- **THEN** the list holds the tasks labelled `cli`, `docs` or both, and the top bar names both labels

#### Scenario: Remove the filter
- **WHEN** the list is filtered on `cli` and a person presses `L`
- **THEN** the top bar shows label `any` and tasks without `cli` are listed again
