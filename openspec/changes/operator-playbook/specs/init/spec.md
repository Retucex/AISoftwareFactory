## ADDED Requirements

### Requirement: Playbook in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent to read the repo's playbook and the workspace's, where they exist, before testing, releasing or taking up production work, and where each lives at each footprint. It SHALL say that an action the playbook does not mention keeps the ask-first rule, and that what the person says about these stages is written to the playbook in the same session.

#### Scenario: Asked to release
- **WHEN** the person says "release this" in a repo whose playbook describes its release
- **THEN** the agent reads the playbook before its first release step

#### Scenario: Preference given in a session
- **WHEN** the person says "from now on, deploy to staging after each merge"
- **THEN** the agent adds it to the repo's playbook in that session, not only to its memory
