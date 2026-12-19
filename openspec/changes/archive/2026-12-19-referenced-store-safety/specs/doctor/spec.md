## MODIFIED Requirements

### Requirement: Fixes are offered, not forced
Doctor SHALL ask before each fix, SHALL take fixes without asking under `--yes` except cloning a referenced store, SHALL only report under `--check` or without a terminal, and SHALL exit non-zero while a problem remains.

#### Scenario: CI check
- **WHEN** doctor runs with `--check` and a tool is missing
- **THEN** it changes nothing and exits non-zero

### Requirement: Referenced stores resolved through the registry
For a store listed with `git:` and no `path:`, doctor SHALL take the folder OpenSpec has registered for its id as the store's local path. It SHALL accept the store when that folder exists and its `origin` remote names the same repo as the `git:` URL; the SSH and HTTPS forms of one repo are the same. A folder with no `origin` SHALL be a warning.

#### Scenario: Existing clone
- **WHEN** `factory.yml` lists `org-platform` with `git:` and OpenSpec has `org-platform` registered at an existing clone of that URL
- **THEN** doctor reports it registered and clones nothing

#### Scenario: Same repo, other form of URL
- **WHEN** `factory.yml` lists `git@host:org/platform.git` and the registered clone's `origin` is `https://host/org/platform`
- **THEN** doctor reports the store registered

#### Scenario: Other origin
- **WHEN** `org-platform` is registered at a clone whose `origin` is a different repo
- **THEN** doctor names both URLs and the fixes, says nothing about freshness, and exits non-zero

### Requirement: Referenced stores cloned when missing
When a `git:` store's id is not registered and doctor runs in a terminal without `--yes` or `--check`, it SHALL ask whether to clone it into `stores/<id>` under the factory data folder (`FACTORY_HOME`, else `XDG_DATA_HOME/factory`, else `~/.local/share/factory`), at `ref:` when given, and register it. Otherwise, or when declined, it SHALL clone nothing, SHALL name both fixes (that clone, or registering an existing one) and SHALL count the store as a problem.

#### Scenario: New teammate
- **WHEN** `org-platform` is not registered, doctor runs in a terminal and the person answers yes
- **THEN** it clones the URL into `<data folder>/stores/org-platform`, registers it, and reports it registered

#### Scenario: Pinned ref
- **WHEN** the store lists `ref: v2` and doctor clones it
- **THEN** the clone is checked out at `v2`

#### Scenario: Fixes taken without asking
- **WHEN** doctor runs with `--yes` and `org-platform` is not registered
- **THEN** it clones nothing, names both fixes, and exits non-zero

#### Scenario: CI check
- **WHEN** doctor runs with `--check` and `org-platform` is not registered
- **THEN** it clones nothing, names both fixes, and exits non-zero

### Requirement: Referenced store freshness reported
For each registered `git:` store, doctor SHALL fetch its clone and report how many commits it is behind its ref (`ref:`, else the remote's default branch). Under `--check` it SHALL NOT contact the remote and SHALL say that freshness was not checked. Being behind SHALL be a warning and SHALL NOT fail doctor. Doctor SHALL NOT pull, check out or otherwise change a clone after cloning it, and SHALL warn without failing when the fetch fails.

#### Scenario: Stale clone
- **WHEN** the remote has 3 commits the clone's ref does not and doctor runs without `--check`
- **THEN** doctor warns that `org-platform` is 3 commits behind, leaves the clone unchanged, and still exits 0 if nothing else is wrong

#### Scenario: Check contacts no remote
- **WHEN** doctor runs with `--check` and `org-platform` is registered at a clone of its URL
- **THEN** it fetches nothing, says freshness was not checked, and does not fail on it

#### Scenario: Offline
- **WHEN** the fetch fails
- **THEN** doctor warns that freshness was not checked and does not fail on it

## ADDED Requirements

### Requirement: Clone of another repo refused
When a `git:` store's id is registered at a folder whose `origin` names another repo, doctor SHALL count the store as a problem, SHALL name both URLs and the fixes, and SHALL NOT report the clone's freshness.

#### Scenario: Fixes taken without asking
- **WHEN** doctor runs with `--yes` and `org-platform` is registered at a clone of another repo
- **THEN** it leaves the registration as it is, names both URLs and the fixes, and exits non-zero
