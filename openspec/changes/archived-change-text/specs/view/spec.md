## ADDED Requirements

### Requirement: Archived change text
For an archived change, the view's text pane SHALL show, read-only from the change's archive folder, its `proposal.md`, then its `design.md` if there is one, then each delta spec under a heading naming the spec, since `openspec show` does not find archived changes (conventions §5.2).

#### Scenario: Archived change selected
- **WHEN** a person selects an archived change with a proposal and two delta specs
- **THEN** the text pane shows the proposal, then the two deltas, each under its spec's name

#### Scenario: Nothing to show
- **WHEN** the archive folder has no proposal, design or delta spec
- **THEN** the text pane shows a short note naming the folder
