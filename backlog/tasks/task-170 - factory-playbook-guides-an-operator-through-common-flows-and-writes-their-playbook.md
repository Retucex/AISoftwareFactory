---
id: TASK-170
title: >-
  /factory-playbook guides an operator through common flows and writes their
  playbook
status: To Do
assignee: []
created_date: '2026-12-20T04:44:15Z'
updated_date: '2026-12-20T04:53:35Z'
labels:
  - ready-for-agent
  - operator-playbook
dependencies:
  - TASK-169
references:
  - >-
    backlog/decisions/decision-21 -
    An-operator-playbook-says-what-the-factory-does-in-test-release-and-operate.md
documentation:
  - openspec/changes/operator-playbook/specs/playbook/spec.md
priority: medium
ordinal: 188000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change operator-playbook (decision-21). A blank page is hard to fill, so an operator who wants a playbook needs a guide. It is opt-in: nobody has to run it. The common flows are in the change's proposal, describe steps and never a tool, and are still marked there as a guess.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 /factory-playbook reads the repo's CI, deploy scripts and contributing guide, and says how the repo seems to test and release before asking anything
- [ ] #2 For each of the three stages it offers the common flows, the best fit first, and always 'describe it yourself' and 'skip'
- [ ] #3 It shows the playbook before writing it, and run again it changes the existing playbook instead of starting over
- [ ] #4 /factory-register offers it once, and registration completes the same when the person declines
- [ ] #5 The skill names no vendor or tool as part of a flow
- [ ] #6 The user guide and workflow.md §8 and §9 describe /factory-playbook
<!-- AC:END -->
