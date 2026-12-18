# doctor Specification

## Purpose

Check a machine against a workspace's `factory.yml` and offer to fix what is missing (docs/distribution.md §3).

Code: `groma:doctorcommand`.

## Requirements

### Requirement: Workspace toolkit version
`factory doctor` SHALL find `factory.yml` in the current folder or above it, or from `--workspace`, and SHALL stop with a clear message when the workspace asks for a toolkit version other than the running one.

#### Scenario: Other version
- **WHEN** `factory.yml` names a toolkit version that is not installed
- **THEN** doctor says which version the workspace needs and how to install it

### Requirement: Binary and tools checked
Doctor SHALL check that the release's factory binary has the lockfile's sha256 for this platform, failing when it does not and only warning for a local build, and SHALL run each pinned tool's `--version`, failing when one does not run.

#### Scenario: Tool does not run
- **WHEN** a pinned tool is installed at the right version but `<tool> --version` fails
- **THEN** doctor reports it and exits non-zero

#### Scenario: Optional tool missing
- **WHEN** groma is not installed
- **THEN** doctor reports it as missing without failing

### Requirement: Stores registered
Doctor SHALL register on this machine every OpenSpec store listed under `stores:` in `factory.yml`.

#### Scenario: Unregistered store
- **WHEN** `factory.yml` lists a store this machine has not registered
- **THEN** doctor offers to register it, and `--yes` registers it

### Requirement: Fixes are offered, not forced
Doctor SHALL ask before each fix, SHALL take fixes without asking under `--yes`, SHALL only report under `--check` or without a terminal, and SHALL exit non-zero while a problem remains.

#### Scenario: CI check
- **WHEN** doctor runs with `--check` and a tool is missing
- **THEN** it changes nothing and exits non-zero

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

### Requirement: Factory skills checked
Doctor SHALL report, after an adapter has been set up, factory skills missing from or older than the release, and each fork the lockfile lists whose deny rule is missing from the settings.

#### Scenario: Deny rule missing
- **WHEN** the lockfile lists `to-tickets` as forked and the settings have no `Skill(mattpocock-skills:to-tickets)` deny rule
- **THEN** doctor reports it and names `factory adapter claude-code` as the fix

### Requirement: Outside installs reported
Doctor SHALL report an upstream skills plugin installed outside the factory as information only, and SHALL NOT remove it or offer to.

#### Scenario: Official marketplace copy
- **WHEN** `mattpocock-skills` is also installed from another marketplace
- **THEN** doctor names it as installed outside the factory and changes nothing
