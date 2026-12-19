## ADDED Requirements

### Requirement: Sources as cites links
`factory links` SHALL show, for a knowledge doc, each `sources:` entry whose `resource` resolves to a task, decision, change, spec or knowledge doc in the workspace as a **cites** link, and SHALL show the same link on the cited item as **cited by**. An entry that is a URL or resolves to nothing in the workspace SHALL NOT be shown as a link.

#### Scenario: Doc citing a task
- **WHEN** `knowledge/research/a.md` has a source whose resource is the file of TASK-7
- **THEN** `factory links knowledge/research/a.md` lists TASK-7 under cites, and `factory links TASK-7` lists the doc under cited by

#### Scenario: URL source
- **WHEN** a doc's only source is an `https://` URL
- **THEN** links shows no cites link for it
