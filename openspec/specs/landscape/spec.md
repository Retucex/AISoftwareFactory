# landscape Specification

## Purpose

The team and org view: `/factory-landscape` rebuilds the `system` docs in a workspace's `architecture/` from the groma maps of its registered repos.

## Requirements

### Requirement: Landscape rebuilt from maps
`/factory-landscape` SHALL read the groma map of each active registered repo through groma's commands and SHALL write one `system` doc in `architecture/` per system a map holds, with its description, what it uses and what uses it. It SHALL be user-only, and `factory index` SHALL pass on the docs it writes.

#### Scenario: Two related repos
- **WHEN** `web-shop`'s map shows a relationship to an external system `Orders API`, and the registered repo `orders-api` has a system of that name
- **THEN** `web-shop`'s doc lists Orders API under Uses with a link to its doc, and Orders API's doc lists Web Shop under Used by

#### Scenario: Map at footprint none
- **WHEN** a repo at footprint `none` has its map in the workspace and no checkout on this machine
- **THEN** its map is read from `targets/<repo>/groma/`

### Requirement: Unreadable repos skipped
The skill SHALL name each active repo it cannot read (no map, a map with no system, no checkout on this machine) with the reason and the command that fixes it, and SHALL go on with the others. A skipped repo's doc, and the relationships its map stated when last read, SHALL stay.

#### Scenario: No checkout
- **WHEN** a repo at footprint `full` has no checkout on this machine
- **THEN** the answer names it as skipped for that reason, and the other repos' docs are written

#### Scenario: Read before, skipped now
- **WHEN** a repo whose map stated a relationship to Orders API is skipped on a later run
- **THEN** Orders API's doc still lists that relationship under Used by

### Requirement: Hand-written text survives
The skill SHALL write only inside its marked block of a `system` doc that exists, plus a `title` or `description` that still equals what the block held, and SHALL delete no doc. A run with unchanged maps SHALL change no file.

#### Scenario: Second run
- **WHEN** the skill runs twice with no change to a map
- **THEN** the second run leaves `architecture/` and `knowledge/index.md` unchanged

#### Scenario: Edited doc
- **WHEN** a person has changed a doc's `description` and added a section below the block, and its map gains a relationship
- **THEN** the next run adds the relationship in the block and keeps the description and the section

#### Scenario: System gone
- **WHEN** a doc's element is no longer in a map the skill read, or its repo is archived or no longer registered
- **THEN** the doc stays, and the answer names it and proposes `status: retired`

### Requirement: Only relationships the maps show
The skill SHALL write only relationships a map states. It SHALL link an external system to a registered one when their names are equal, or when a person settled the match in the doc's own text; SHALL write a near match as a `> [!question] Guess` callout, unlinked; and SHALL name any other as external.

#### Scenario: Near match
- **WHEN** a map's external system is `Reports service` and a registered repo is `reports`
- **THEN** the row stays unlinked and a guess callout names the repo it may be

### Requirement: Product repos unchanged
The skill SHALL write only in the workspace. A missing, stale or uncurated map SHALL be reported with the command that fixes it, for the person to run.

#### Scenario: Repo without a map
- **WHEN** a repo at footprint `specs` has no groma map
- **THEN** the answer names `factory map <repo>`, and the repo's working tree is unchanged
