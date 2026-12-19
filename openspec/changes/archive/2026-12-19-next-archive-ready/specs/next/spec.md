## ADDED Requirements

### Requirement: Changes ready to archive
Next SHALL list each active change that has at least one slice task and whose slice tasks are all Done, using the same rule as index's finished-change report, and SHALL name `openspec archive <change>`.

#### Scenario: All slices done
- **WHEN** both tasks labelled `login` are Done and change `login` is active
- **THEN** next lists `login` as ready to archive

#### Scenario: Slice open
- **WHEN** one task labelled `login` is In Progress
- **THEN** next does not list `login` as ready to archive

### Requirement: Changes with no slices
Next SHALL list each active change that no task is labelled with.

#### Scenario: Just promoted
- **WHEN** change `search` is active and no task carries the label `search`
- **THEN** next lists `search` as having no slices yet

### Requirement: Label filter on changes
With `--label`, next SHALL list only the changes the label names, those with a slice task carrying the label, and those in the store of the repo the label names.

#### Scenario: Repo label
- **WHEN** change `cart` in `targets/shop/` has no slices and a person runs `factory next --label shop`
- **THEN** next lists `cart` as having no slices yet, and no change of another repo
