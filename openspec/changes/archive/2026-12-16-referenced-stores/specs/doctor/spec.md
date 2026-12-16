## ADDED Requirements

### Requirement: Referenced stores resolved through the registry
For a store listed with `git:` and no `path:`, doctor SHALL take the folder OpenSpec has registered for its id as the store's local path. It SHALL accept the store when that folder exists, and SHALL warn, without failing, when the folder's `origin` remote is not the `git:` URL.

#### Scenario: Existing clone
- **WHEN** `factory.yml` lists `org-platform` with `git:` and OpenSpec has `org-platform` registered at an existing clone of that URL
- **THEN** doctor reports it registered and clones nothing

#### Scenario: Other origin
- **WHEN** `org-platform` is registered at a clone whose `origin` is a different URL
- **THEN** doctor warns naming both URLs and does not fail on it

### Requirement: Referenced stores cloned when missing
When a `git:` store's id is not registered, doctor SHALL offer to clone it into `stores/<id>` under the factory data folder (`FACTORY_HOME`, else `XDG_DATA_HOME/factory`, else `~/.local/share/factory`), at `ref:` when given, and then register it. Under `--yes` it SHALL clone without asking. When declined, under `--check` or without a terminal, it SHALL change nothing, SHALL name both fixes (that clone, or `openspec store register <folder> --id <id>`) and SHALL count the store as a problem.

#### Scenario: New teammate
- **WHEN** `org-platform` is not registered and doctor runs with `--yes`
- **THEN** it clones the URL into `<data folder>/stores/org-platform`, registers it, and reports it registered

#### Scenario: Pinned ref
- **WHEN** the store lists `ref: v2` and doctor clones it
- **THEN** the clone is checked out at `v2`

#### Scenario: CI check
- **WHEN** doctor runs with `--check` and `org-platform` is not registered
- **THEN** it clones nothing, names both fixes, and exits non-zero

### Requirement: Referenced store freshness reported
For each registered `git:` store, doctor SHALL fetch its clone and report how many commits it is behind its ref (`ref:`, else the remote's default branch). This SHALL be a warning and SHALL NOT fail doctor. Doctor SHALL NOT pull, check out or otherwise change a clone after cloning it, and SHALL warn without failing when the fetch fails.

#### Scenario: Stale clone
- **WHEN** the remote has 3 commits the clone's ref does not
- **THEN** doctor warns that `org-platform` is 3 commits behind, leaves the clone unchanged, and still exits 0 if nothing else is wrong

#### Scenario: Offline
- **WHEN** the fetch fails
- **THEN** doctor warns that freshness was not checked and does not fail on it
