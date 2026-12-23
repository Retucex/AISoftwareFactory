## MODIFIED Requirements

### Requirement: Repo name
The repo's name SHALL be its folder name in lowercase kebab-case unless `--name` gives another, and SHALL be used for its `repos/` doc, its `targets/` folder, its OpenSpec store id and its label. Register SHALL refuse the name `global`, which marks work that belongs to no repo.

#### Scenario: Mixed-case folder
- **WHEN** the folder is `TeensyPilot`
- **THEN** the repo is registered as `teensypilot`

#### Scenario: Reserved name
- **WHEN** the folder is `Global` and no `--name` is given
- **THEN** register writes nothing, says the name is reserved and names `--name`
