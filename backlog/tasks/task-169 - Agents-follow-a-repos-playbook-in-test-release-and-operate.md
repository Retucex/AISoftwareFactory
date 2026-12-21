---
id: TASK-169
title: Agents follow a repo's playbook in test, release and operate
status: Done
assignee: []
created_date: '2026-12-20T04:44:14Z'
updated_date: '2026-12-21T02:49:08Z'
labels:
  - ready-for-agent
  - operator-playbook
dependencies: []
references:
  - >-
    backlog/decisions/decision-21 -
    An-operator-playbook-says-what-the-factory-does-in-test-release-and-operate.md
documentation:
  - openspec/changes/archive/2026-12-20-operator-playbook/specs/playbook/spec.md
  - openspec/changes/archive/2026-12-20-operator-playbook/specs/init/spec.md
modified_files:
  - templates/workspace/CLAUDE.md
  - docs/conventions.md
  - docs/workflow.md
  - README.md
  - docs/user-guide.md
  - tools/factory/Factory.Tests/MachineCommandTests.cs
priority: medium
ordinal: 187000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change operator-playbook (decision-21). An operator has no place to say how their software is tested, released and operated, so an agent either guesses or stops at archiving the change. The playbook is free text that links skills, scripts and anything else; nothing parses it. It follows the repo's footprint, beside the skills' config, and one at the workspace root is the default for all repos.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The conventions and the agent-facing rules say where playbook.md lives at each footprint, that the repo's wins over the workspace's, and that an agent reads it before testing, releasing or taking up production work
- [x] #2 The rules say that an action the playbook does not mention keeps the ask-first rule, and that a preference the person gives in a session is written to the playbook in that session
- [x] #3 The rules say that an agent repeating the same playbook steps offers to turn them into a linked script or skill, and does so only on a yes
- [x] #4 With no playbook, agents do what workflow.md §1 gives as the default
- [x] #5 The user guide says how to write a playbook by hand, with an example that links a script and a skill
- [x] #6 The rules say that a playbook never widens a repo's footprint or overrides its team's rules, and that the agent names such a conflict
- [x] #7 The rules say that where the playbook is silent on something the work needs, the agent asks and offers to add the answer, and that it never stops only because there is no playbook
- [x] #8 A test checks that the CLAUDE.md factory init writes holds the playbook rule
- [x] #9 README and workflow.md §1 no longer mark the playbook as planned
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-20: rule 16 in templates/workspace/CLAUDE.md (existing workspaces get it via factory refresh); conventions §2.3 layout and Playbook paragraph; workflow §1 paragraph; user guide 'Say how you test, release and operate: the playbook' with example; test Init_writes_the_playbook_rule. dotnet test: 719 passed.
<!-- SECTION:NOTES:END -->
