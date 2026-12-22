## ADDED Requirements

### Requirement: Global change promoted and sliced
`/factory-promote` SHALL write a global change in the workspace's own `openspec/`, creating it first when the workspace has none. In a workspace with a registered repo, `/factory-slice` SHALL label the slices of a global change `global`.

#### Scenario: First global change of a personal workspace
- **WHEN** a person promotes an idea with empty `repos` in a personal workspace with no `openspec/`
- **THEN** the workspace has an `openspec/` with the change in it, and `factory index` validates that store

#### Scenario: Slices
- **WHEN** a person slices that change and approves the slices
- **THEN** each task has the change's name and `global` as labels
