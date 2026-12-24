## ADDED Requirements

### Requirement: Missing boards made
Refresh SHALL make the board of each registered repo at `none` or `specs` that has none, with its default short, and SHALL leave the tasks and decisions on the workspace's board, and that board's prefix, as they are. When a default short is not allowed or is taken, refresh SHALL name the repo and `factory register <path> --prefix`, which makes the board of a repo that is already registered, and go on with the rest. With `--check` it SHALL only list the missing boards.

#### Scenario: Older workspace
- **WHEN** a workspace with the prefix `WS` has `api` at `none` with an open task `WS-4`, and a person runs `factory refresh`
- **THEN** `targets/api/backlog/` exists with the short `API`, and `WS-4` is still on the workspace's board
