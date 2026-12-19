## ADDED Requirements

### Requirement: Spec code on the map
For each living spec in each store it reads, index SHALL warn about each element on the `Code:` line of its Purpose that its groma map does not hold, naming the spec, the element and `factory map`. It SHALL be a warning only, even with `--check`. An element whose map is missing, or cannot be checked because groma is not installed, SHALL NOT be reported.

#### Scenario: Element not on the map
- **WHEN** spec `links` has ``Code: `groma:linkscommand`, `groma:workgraph`.`` and the workspace's map holds only `linkscommand`
- **THEN** index warns naming `spec:links` and `groma:workgraph`, says nothing about `linkscommand`, and `factory index --check` still passes

#### Scenario: Spec in a repo's store
- **WHEN** a spec in `targets/pilot/openspec/` names `groma:motor` on its `Code:` line and the map in `targets/pilot/` does not hold `motor`
- **THEN** index warns naming the spec, its repo and `groma:pilot/motor`

#### Scenario: No map
- **WHEN** a spec names `groma:pilot/motor` and `targets/pilot/` has no map
- **THEN** index gives no such warning about `motor`

#### Scenario: Named outside the Code line
- **WHEN** a spec's Purpose mentions `groma:old-driver` in a sentence and its `Code:` line does not name it
- **THEN** index says nothing about `old-driver`
