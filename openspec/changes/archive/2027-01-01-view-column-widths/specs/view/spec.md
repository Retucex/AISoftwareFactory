## ADDED Requirements

### Requirement: Columns follow the content and the window
Each column of a list SHALL be as wide as its longest value while the rows fit the list. When they do not fit, the widest columns SHALL give way first, sharing the space left evenly, and a cut value SHALL end in `…`. The title, last in the row, SHALL run to the edge of the list. Kind, status and priority SHALL never be cut.

#### Scenario: Room for the names
- **WHEN** the specs list holds `attitude-control (teensypilot)` in a list 100 columns wide
- **THEN** the row shows the whole name

#### Scenario: A narrow list
- **WHEN** a doc's name of 40 characters and its title of 60 share a list with room for 50
- **THEN** both are cut, and shorter columns such as the status stay whole

### Requirement: Room for IDs
A task's ID SHALL take at most 24 columns: 7 for the prefix, 1 for the hyphen and 16 for the number. An ID or name SHALL NOT be cut below 24 columns to make room for others. Kind, status and priority SHALL never be cut.

#### Scenario: Long titles
- **WHEN** a narrow list holds `TP-12 (teensypilot)` with a title of 90 characters
- **THEN** the ID is whole

#### Scenario: Long name in a narrow list
- **WHEN** a doc's name of 40 characters shares a narrow list with a long title
- **THEN** at least 24 columns show the name

### Requirement: Columns follow a resize
When the list's width changes, `factory view` SHALL work out the columns again and keep the selected item.

#### Scenario: Terminal made wider
- **WHEN** a name is cut in a narrow terminal and a person widens it enough
- **THEN** the whole name shows without a key press, and the same item is selected
