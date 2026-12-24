## MODIFIED Requirements

### Requirement: A task's repos
A task on the workspace's board SHALL belong to each registered repo whose name it has as a label. It SHALL be global when it has the label `global` and no repo's, and unassigned when it has neither. A task on a repo's own board, at any footprint, SHALL belong to that repo.

#### Scenario: Repo at none
- **WHEN** a task on the board `targets/api/backlog/` has no labels
- **THEN** it belongs to `api`

#### Scenario: Two repos
- **WHEN** a task is labelled `api` and `shop`, both registered
- **THEN** it belongs to both

#### Scenario: No label
- **WHEN** a task on the workspace's board has neither a repo's name nor `global` as a label
- **THEN** it is unassigned, not global

#### Scenario: Repo's own board
- **WHEN** a task on the board of `pilot`, at `full`, has no labels
- **THEN** it belongs to `pilot`
