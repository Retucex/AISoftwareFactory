## ADDED Requirements

### Requirement: Repo registered with no map
`factory map` with no repo SHALL skip a repo whose doc says `map: none` and name it. `factory map <repo>`, given that repo, SHALL set up its map as register would and take the key out of its doc.

#### Scenario: All repos
- **WHEN** `quiet` was registered with `--no-map` and a person runs `factory map`
- **THEN** `quiet` is named as skipped and its checkout is unchanged

#### Scenario: Map wanted after all
- **WHEN** the person runs `factory map quiet`
- **THEN** its map is set up and scanned, and its doc no longer says `map: none`

## MODIFIED Requirements

### Requirement: Repo found by name or checkout
`factory map` SHALL take a repo's id or the path of its checkout. A path SHALL find the workspace that registered the repo (`repo-lookup`) and record the checkout on this machine. With no repo it SHALL map every registered repo whose checkout this machine has recorded (register records it too), and name the ones it skipped.

#### Scenario: Checkout given by path
- **WHEN** a person runs `factory map .` inside a registered repo's checkout that this machine has not recorded
- **THEN** the map is refreshed, and later `factory map <repo>` finds the checkout

#### Scenario: Repo not checked out
- **WHEN** a registered repo's checkout is not on this machine
- **THEN** `factory map` with no repo skips it, names it, and exits zero
