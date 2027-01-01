# item-ownership Specification

## Purpose

Say which registered repos an item of the workspace belongs to, or that it is global: it belongs to none of them.

Code: `groma:itemowners`.

## Requirements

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

### Requirement: A doc's repos
A knowledge doc SHALL belong to the repos its `repos` names, and SHALL be global when that is empty or missing. A repo doc SHALL belong to its own repo.

#### Scenario: Empty list
- **WHEN** a research note has `repos: []`
- **THEN** it is global

### Requirement: A decision's repo
A decision on the workspace's board SHALL belong to the registered repo whose name and a colon start its title, in any case, and SHALL be global otherwise. A decision on a repo's own board SHALL belong to that repo.

#### Scenario: Prefix
- **WHEN** a decision is titled `api: Paging uses cursors` and `api` is registered
- **THEN** it belongs to `api`

#### Scenario: Other prefix
- **WHEN** a decision's title starts with `note:` and no repo has that name
- **THEN** it is global

### Requirement: A change's repo
A change or spec SHALL belong to the repo whose store or checkout holds it, and SHALL be global in the workspace's own `openspec/`.

#### Scenario: Store of a repo
- **WHEN** change `paging` is in `targets/api/`
- **THEN** it belongs to `api`
