# doctor Specification

## Purpose

Check a machine against a workspace's `factory.yml` and offer to fix what is missing (docs/distribution.md §3).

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
