## ADDED Requirements

### Requirement: Hand-off to groma's map
In `factory view`, `g` SHALL suspend the view and run `groma view` full screen, with no target, in the folder of a map: the map of the selected groma element link or item, else of the selected item's repo, else the workspace's own map. When groma exits, the view SHALL come back with its selection and read the workspace again. When there is no map or groma is not installed, `g` SHALL say so in the status line and change nothing.

#### Scenario: Open an element's map
- **WHEN** the links of a task show `groma:teensypilot/imu-driver` selected and a person presses `g`
- **THEN** `groma view` runs in `targets/teensypilot/` and, after the person quits it, the view shows the same task and link

#### Scenario: No map
- **WHEN** the selected item's repo has no map and a person presses `g`
- **THEN** the status line says there is no map and names `factory map <repo>`
