---
id: TASK-20
title: 'factory register: add a repo to a workspace at any footprint'
status: To Do
assignee: []
created_date: '2026-12-12T01:28:02Z'
updated_date: '2026-12-12T02:59:46Z'
labels:
  - build
dependencies: []
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
priority: high
ordinal: 28000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Script the hand steps from TASK-6.3 (brownfield finding 4): OpenSpec store, factory.yml entry, repos/ doc, agents/ docs from templates (tracker, triage labels, a new domain.md template for none, and a standards doc or an explicit 'none documented'), product glossary, .git/info/exclude entries. Settle targets/<repo> naming in conventions §2.3 first (finding 5).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory register suggests the default workspace from the machine list; the person chooses
- [ ] #2 docs/user-guide.md updated (TASK-32)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
decision-6: write factory register in C#, after TASK-35 (skeleton) lands.
<!-- SECTION:NOTES:END -->
