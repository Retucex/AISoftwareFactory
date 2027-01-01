## ADDED Requirements

### Requirement: Proposed specs in the view
The specs list SHALL hold each spec that an active change adds and that is not a living spec yet, once, with the status `proposed`. Following a link to one SHALL show it.

#### Scenario: First specs of a repo
- **WHEN** an active change adds `deck-audio` and a person opens the specs list
- **THEN** the list holds `deck-audio` with the status `proposed`

#### Scenario: Follow the change's link
- **WHEN** a person follows the change's link to `deck-audio`
- **THEN** the view shows `deck-audio`, and `Backspace` returns to the change

#### Scenario: A living spec being changed
- **WHEN** an active change modifies the living spec `view`
- **THEN** the list holds `view` once, with no status

### Requirement: Text of a proposed spec
The text of a proposed spec SHALL be the delta spec of each active change that adds it, each after a line that names the change.

#### Scenario: Read before approval
- **WHEN** a person selects the proposed spec `deck-audio`
- **THEN** the text names the change and shows the requirements it adds
