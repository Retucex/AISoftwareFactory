## MODIFIED Requirements

### Requirement: New workspace
`factory init <folder>` SHALL create, in an empty or missing folder, a git repo with Backlog.md, `factory.yml`, `GLOSSARY.md`, `CLAUDE.md`, `knowledge/` and `targets/`, and SHALL record the rendered templates in `.factory/rendered`.

#### Scenario: Personal workspace
- **WHEN** a person runs `factory init ~/my-factory`
- **THEN** the folder is a workspace of kind `personal`, its Backlog.md project is named `my-factory` and its first task is `TASK-1`

#### Scenario: Team workspace
- **WHEN** a person runs `factory init --kind team <folder>`
- **THEN** the workspace also holds an OpenSpec store listed in `factory.yml` with `path: .` and an `architecture/` folder
