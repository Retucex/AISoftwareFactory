# copilot-adapter Specification

## Purpose

Set up GitHub Copilot CLI on a machine for the factory, and read its sessions: `factory adapter copilot` and its removal, doctor's and releases' checks of the Copilot settings, and Copilot's logs in `factory usage` (adapters/copilot/README.md).

Code: `groma:copilotadapter`, `groma:copilotlog`.

## Requirements

### Requirement: Skills keep their names
`factory adapter copilot` SHALL list in the user's Copilot settings the release's factory skills folder and each skill the pinned skills repos publish, so that each runs as `/<skill>`. It SHALL leave out every skill the lockfile lists under `forks:`, and skills a repo holds but does not publish.

#### Scenario: Factory skill
- **WHEN** a person runs `factory adapter copilot` and types `/factory-grill` in an interactive Copilot CLI session
- **THEN** Copilot runs the release's `factory-grill` skill

#### Scenario: Forked original
- **WHEN** the lockfile lists `grill-with-docs` under a skills repo that publishes it
- **THEN** the settings do not list `grill-with-docs`, and list the repo's other published skills

### Requirement: Session hooks and guard
The adapter SHALL write three `SessionStart` hooks, for the workspace context, the repo list and the notices, and a `PreToolUse` guard on file edits, all running `factory hook`. When the guard's program is not on the machine, the edit SHALL go through.

#### Scenario: Session in a registered repo
- **WHEN** a Copilot CLI session starts in a registered repo
- **THEN** the model's context holds the workspace's path, the repo doc, the footprint and the workspace's `CLAUDE.md`

#### Scenario: Factory uninstalled
- **WHEN** the launcher is deleted and the hooks are still in the settings
- **THEN** Copilot can still edit files

#### Scenario: Session in a folder of repos
- **WHEN** a Copilot CLI session starts in a folder outside any repo that holds registered repos
- **THEN** the model's context holds the workspace's instructions, the repo list and the active notices

### Requirement: The person's settings kept
Running the adapter SHALL keep every setting it did not write and save the previous file beside it. Running it again SHALL replace what an earlier run or release wrote, and `--remove` SHALL take out exactly that. It SHALL write nothing when the release is not installed or the settings cannot be read.

#### Scenario: Upgrade
- **WHEN** the settings list the skills of release 0.6.0 and a person runs the adapter of 0.7.0
- **THEN** only the skills of 0.7.0 are listed, beside the person's own folders, and each hook is there once

#### Scenario: Removed
- **WHEN** the person runs `factory adapter copilot --remove`
- **THEN** the factory's skill folders and hooks are gone and their own settings are unchanged

### Requirement: Doctor checks the Copilot setup
Once the adapter is set up, doctor SHALL fail when the listed skills are not this release's or a hook runs a program that does not exist, and SHALL warn when a hook names a release although the launcher is there, naming `factory adapter copilot` as the fix. Before that it SHALL say nothing about Copilot.

#### Scenario: Skills from an older release
- **WHEN** the settings list an older release's skills
- **THEN** doctor fails and names `factory adapter copilot`

#### Scenario: Not set up
- **WHEN** a person uses only Claude Code
- **THEN** doctor does not mention Copilot

### Requirement: Release in use by Copilot kept
`factory releases` SHALL count a release as in use when the user's Copilot settings name its folder, and SHALL remove nothing while those settings cannot be read.

#### Scenario: Skills listed from a release
- **WHEN** the Copilot settings list skills in release 0.4.0 and a person runs `factory releases --remove`
- **THEN** 0.4.0 is not offered, and the list names the settings file

### Requirement: Copilot sessions in the usage report
`factory usage` SHALL read Copilot CLI's session logs through an adapter that writes one usage row per model call, with the input counted without its cached part.

#### Scenario: Copilot session
- **WHEN** a person asks for the usage of a Copilot CLI session with three model calls
- **THEN** the report counts three calls, with their tokens per model
