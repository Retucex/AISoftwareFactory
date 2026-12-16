# init Specification

## Purpose

Create a workspace from the templates and list it on this machine (docs/user-guide.md §2).

## Requirements

### Requirement: New workspace
`factory init <folder>` SHALL create, in an empty or missing folder, a git repo with Backlog.md, `factory.yml`, `GLOSSARY.md`, `CLAUDE.md`, `knowledge/` and `targets/`, and SHALL record the rendered templates in `.factory/rendered`.

#### Scenario: Personal workspace
- **WHEN** a person runs `factory init ~/my-factory`
- **THEN** the folder is a workspace of kind `personal`, its Backlog.md project is named `my-factory` and its task prefix is the name's initials (`MF`)

#### Scenario: Team workspace
- **WHEN** a person runs `factory init --kind team <folder>`
- **THEN** the workspace also holds an OpenSpec store listed in `factory.yml` with `path: .` and an `architecture/` folder

### Requirement: Existing workspace only listed
Init SHALL NOT change a folder that already has `factory.yml`; it SHALL only add it to the machine list (`~/.config/factory/workspaces`), whose first entry is the default workspace.

#### Scenario: Second machine
- **WHEN** a person runs `factory init` on a cloned workspace
- **THEN** no file in it changes and the folder is listed on this machine

### Requirement: Never turns a repo into a workspace
Init SHALL refuse a folder that has files but no `factory.yml`.

#### Scenario: Product repo
- **WHEN** a person runs `factory init` on a product repo
- **THEN** init refuses and writes nothing
