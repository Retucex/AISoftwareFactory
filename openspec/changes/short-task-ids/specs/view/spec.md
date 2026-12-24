## MODIFIED Requirements

### Requirement: Boards and stores of the repos
The view SHALL also list the tasks and decisions on the board of each registered repo, and the changes and specs of each at `specs` and `full`. What is in the repo SHALL be read from the checkout it runs in when that is the repo's, else the recorded one. Such an item SHALL be marked with its repo, and an ID SHALL be looked up on the item's own board.

#### Scenario: Same ID on two boards
- **WHEN** the workspace and `pilot`, at `full`, both have a TASK-1, and All is chosen
- **THEN** both are listed, `pilot`'s marked with its name, each with its own links and text

#### Scenario: No checkout
- **WHEN** `pilot` has no checkout recorded on this machine and is chosen
- **THEN** the status line says so and names the command that records one, and the other repos' items still show under All
