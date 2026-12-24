## MODIFIED Requirements

### Requirement: Links in a registered repo
In a registered repo, with no workspace folder at or above it and no `--workspace`, `factory links` SHALL act on the workspace that registers the repo and SHALL name its folder, against which the paths it prints resolve. `--json` SHALL keep its shape. In a repo no listed workspace registers it SHALL fail and name `factory register`.

#### Scenario: Repo at none
- **WHEN** a person runs `factory links SHOP-2` in the checkout of `shop`, at `none`, and SHOP-2 is on its board in the workspace
- **THEN** links names the workspace's folder and lists the task's links

#### Scenario: Unregistered repo
- **WHEN** a person runs `factory links WS-2` in a repo no listed workspace registers
- **THEN** it exits non-zero and names `factory register`
