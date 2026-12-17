## MODIFIED Requirements

### Requirement: Footprint decides where files go
Register SHALL write, at footprint `none` (the default), only in the workspace: the store `targets/<name>/` listed in `factory.yml`, its `GLOSSARY.md`, the skills' config in `targets/<name>/agents/` and `knowledge/repos/<name>.md`, changing in the repo only `.git/info/exclude` and the `.groma` symlink it lists. At `specs` it SHALL write the repo doc in the workspace and `openspec/`, `GLOSSARY.md` and `docs/agents/` in the repo; at `full` also `backlog/` and a tracker doc.

#### Scenario: Footprint none
- **WHEN** a person registers a repo with no `--footprint`
- **THEN** `git status` in the repo shows no change

## ADDED Requirements

### Requirement: Map set up and scanned
When groma is installed, register SHALL set up the repo's map (`targets/<name>/groma/` at `none`, reached through the `.groma` symlink; `groma/` in the repo otherwise), add each scanner `groma scanner discover` recommends at exactly the version the lockfile's `scanners` section pins, and run a first `groma scan`, then set back any scanner the scan moved off the lockfile's version, and pass on each error a scanner reports.

#### Scenario: C# repo at footprint none
- **WHEN** a person registers a repo with C# projects and groma is installed
- **THEN** `targets/<name>/groma/` lists `@groma/scanner-csharp` at the lockfile's version, the scan has run, and `git status` in the repo shows no change

#### Scenario: Scanner not pinned
- **WHEN** `groma scanner discover` recommends a scanner the lockfile does not list
- **THEN** register does not add it, and names it in its output

#### Scenario: Scanner fails on a file
- **WHEN** a scanner reports an error during the first scan (as the cpp scanner does on an X-macro it cannot parse)
- **THEN** register prints the scanner's message, says the file can be added to that scanner's `exclude` in the map's `config.json`, and still succeeds

### Requirement: Scanner versions held
Register SHALL set `automaticUpdates` to `false` in the map's `config.json`, changing nothing else in the file, so groma's background updates do not move a scanner off the lockfile's version (decision-15).

#### Scenario: Map set up
- **WHEN** register sets up a map
- **THEN** the map's `config.json` has `automaticUpdates: false`, and its other settings as groma wrote them

### Requirement: groma's AGENTS.md undone at footprint none
At `none`, register SHALL remove the `AGENTS.md` that `groma init` writes into the repo, or restore a tracked `AGENTS.md` to its committed content.

#### Scenario: Repo already tracks AGENTS.md
- **WHEN** the repo tracks an `AGENTS.md` and is registered at `none`
- **THEN** `git status` in the repo shows no change

### Requirement: Registers without groma
When groma is not installed, register SHALL skip the map, say so, and still succeed.

#### Scenario: groma missing
- **WHEN** groma is not installed
- **THEN** register succeeds without a map and says to run `factory map <name>` once groma is installed
