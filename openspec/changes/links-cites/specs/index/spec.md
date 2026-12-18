## ADDED Requirements

### Requirement: Sources count as citations
Index SHALL count a cites link from a doc's `sources:` as that doc citing the item, using the same rule as `factory links`, and SHALL NOT warn that the cited item does not link back.

#### Scenario: Cited only through sources
- **WHEN** `knowledge/research/b.md` is named only in the `sources:` of `knowledge/research/a.md`
- **THEN** review does not list `b.md` as uncited

#### Scenario: No reverse expected
- **WHEN** a doc's sources cite TASK-7 and TASK-7 does not mention the doc
- **THEN** index raises no warning about it
