## ADDED Requirements

### Requirement: Output as JSON
With `--json`, `factory hook session-start` and `factory hook notices` SHALL print the same text as one JSON object, `{"additionalContext": "<text>"}`, for AI tools that read a hook's output only as JSON. When there is no text they SHALL print nothing. With `--json`, `factory hook guard` SHALL also give a refusal on stdout, as `{"permissionDecision": "deny", "permissionDecisionReason": "<reason>"}`, and keep its exit code.

#### Scenario: Registered repo
- **WHEN** `factory hook session-start --json` runs for a session in a registered repo
- **THEN** its output is one JSON object whose `additionalContext` is what the hook prints without `--json`

#### Scenario: Nothing to say
- **WHEN** `factory hook notices --json` runs in a repo no workspace registers
- **THEN** it prints nothing and exits 0

#### Scenario: Refusal explained
- **WHEN** `factory hook guard --json` refuses a file
- **THEN** stdout holds the reason, naming the file and the workspace to write it in, and the exit code is 2

### Requirement: Guard reads each tool's edits
The guard SHALL find the edited files in the event's `file_path`, `notebook_path` or `path`, and in the files a patch adds, updates or moves to. It SHALL refuse the edit when any of them is a factory file the guard refuses.

#### Scenario: Path key
- **WHEN** the event's tool input is `{"path": "docs/adr/0002-x.md"}` in a repo at `none`
- **THEN** the guard exits 2

#### Scenario: Patch with one factory file
- **WHEN** a patch adds `src/a.c` and `openspec/changes/x/proposal.md` in a repo at `none`
- **THEN** the guard exits 2 and names `openspec/changes/x/proposal.md`

#### Scenario: Patch that deletes
- **WHEN** a patch only deletes `docs/adr/0009-draft.md`
- **THEN** the guard lets it through
