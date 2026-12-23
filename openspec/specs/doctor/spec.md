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

### Requirement: Clone of another repo refused
When a `git:` store's id is registered at a folder whose `origin` names another repo, doctor SHALL count the store as a problem, SHALL name both URLs and the fixes, and SHALL NOT report the clone's freshness.

#### Scenario: Fixes taken without asking
- **WHEN** doctor runs with `--yes` and `org-platform` is registered at a clone of another repo
- **THEN** it leaves the registration as it is, names both URLs and the fixes, and exits non-zero

### Requirement: Launcher checked
Doctor SHALL report whether the launcher is at its path (`~/.local/bin/factory`, or `~/.local/bin/factory.exe` on Windows) and current, SHALL offer to write a missing or older one, and SHALL warn when another program is there or when `~/.local/bin` is not on `PATH`. None of these SHALL fail doctor, since `factory env` works without the launcher.

#### Scenario: Launcher missing
- **WHEN** doctor runs with `--yes` and there is no launcher
- **THEN** it writes the launcher

#### Scenario: Folder not on PATH
- **WHEN** the launcher is there and `~/.local/bin` is not on `PATH`
- **THEN** doctor warns and prints the line that adds it

### Requirement: Hook command checked
Once an adapter is set up, doctor SHALL fail when a factory hook in the settings runs a file that does not exist, and SHALL warn when it runs a release's own path although the launcher is there, naming the command that fixes it.

#### Scenario: Release removed
- **WHEN** the hooks run a release that is no longer on the machine
- **THEN** doctor fails and names `factory adapter claude-code`

#### Scenario: Hooks from before the launcher
- **WHEN** the launcher is there and the hooks still name a release's folder
- **THEN** doctor warns and names `factory adapter claude-code`

### Requirement: Model tiers checked
Once the Claude Code adapter is set up, doctor SHALL warn when a definition in the release does not have the model its tier maps to, naming `factory adapter claude-code` as the fix, and SHALL fail when the default workspace's `tiers:` cannot be used. It SHALL change no definition.

#### Scenario: Override changed since
- **WHEN** a person changes `tiers:` in `factory.yml` after running the adapter and a definition uses that tier
- **THEN** doctor warns, names the adapter command, and does not fail on it

### Requirement: Missing hook reported
Once an adapter is set up, doctor SHALL warn when a hook this release's adapter writes is not in that AI tool's settings, naming the `factory adapter` command that adds it.

#### Scenario: Hooks from an older release
- **WHEN** the Claude Code settings hold the hooks of a release that had no repo list hook
- **THEN** doctor warns that it is missing and names `factory adapter claude-code`

#### Scenario: Adapter not set up
- **WHEN** no adapter has been set up for an AI tool
- **THEN** doctor reports no missing hook for it
