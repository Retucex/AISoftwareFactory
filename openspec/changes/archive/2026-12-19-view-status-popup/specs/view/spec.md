## ADDED Requirements

### Requirement: Done tasks hidden at the start
The task list of `factory view` SHALL start without the tasks whose status is the last of the board's statuses. Every other list, and the list of everything, SHALL start with every status shown. The top bar SHALL say which statuses are shown or hidden. `c` SHALL bring back the statuses the list starts with. `S` SHALL show every status, and when every status is shown SHALL hide those the list starts without.

#### Scenario: Open the view
- **WHEN** a person opens the view on a board with statuses `To Do`, `In Progress` and `Done`
- **THEN** the list holds the tasks in `To Do` and `In Progress`, and the top bar shows `status not Done`

#### Scenario: Show every status
- **WHEN** a person presses `S` in the task list as it starts
- **THEN** done tasks are listed too, and `S` again hides them

#### Scenario: Task set to Done
- **WHEN** the selected task gets the status `Done` while done tasks are hidden
- **THEN** it leaves the list and the task that takes its place is selected

### Requirement: Status popup
`s` SHALL open a popup with a checkbox per status of the list shown, in the board's order for tasks, checked for the statuses shown now. When some items have a status and others none, it SHALL have a checkbox for `no status`. `Space` SHALL check or uncheck, `Enter` SHALL apply the choice, and `Esc` SHALL close the popup and leave the list as it was. The list SHALL show only items with a checked status, keep the selected item when it is still shown, and keep its own choice until the view quits.

#### Scenario: Two of three statuses
- **WHEN** a person checks `To Do` and `Done`, unchecks `In Progress` and presses `Enter`
- **THEN** the list holds the tasks in `To Do` and `Done` only

#### Scenario: Leave it
- **WHEN** a person unchecks a status and presses `Esc`
- **THEN** the list and its selection are as before

#### Scenario: No statuses
- **WHEN** a person presses `s` in the specs list
- **THEN** no popup opens and the status line says nothing listed has a status

### Requirement: Hidden statuses give way
A `status:` term in the filter SHALL decide the statuses shown in place of the checked ones; an excluding `-status:` term SHALL only narrow them. Following a link to an item whose status is hidden SHALL show that status and select the item, and going back SHALL hide it again.

#### Scenario: Typed status
- **WHEN** done tasks are hidden and a person types the filter `status:done`
- **THEN** the list holds the done tasks

#### Scenario: Link to a done task
- **WHEN** done tasks are hidden and a person follows a link to a done task
- **THEN** that task is listed and selected, and `Backspace` hides done tasks again
