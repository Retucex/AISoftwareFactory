---
id: TASK-6.5
title: Pick one TeensyPilot change and shape it
status: Done
assignee: []
created_date: '2026-12-11T16:03:08Z'
updated_date: '2026-12-12T00:51:42Z'
labels:
  - build
  - ready-for-human
dependencies:
  - TASK-6.3
  - TASK-5
documentation:
  - docs/workflow.md
parent_task_id: TASK-6
ordinal: 17000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
In a Claude Code session started in the workspace with TeensyPilot added as a working directory, the owner picks one small change, writes it as an idea doc in knowledge/ideas/, and grills it. Decide whether it changes a requirement (OpenSpec change) or takes the fast lane (one task).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Idea doc exists with frontmatter that factory index accepts
- [x] #2 Fast lane or OpenSpec change is decided and noted in the idea doc
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Grilling ran in a session started inside TeensyPilot (not the workspace), with the Claude Code plugin's skills. 4 rounds, all recommendations accepted. Output: idea doc knowledge/ideas/pilot2-flight-core-refactor.md, 15 glossary terms, decision-1 in the workspace backlog. Friction: (1) Because the session started in the product repo, the workspace CLAUDE.md never loaded, and domain-modeling wrote GLOSSARY.md and docs/adr/0001-*.md into TeensyPilot, breaking footprint none; moved them to the workspace by hand (glossary + backlog decision). (2) domain-modeling does not read docs/agents/domain.md at all: it hard-codes GLOSSARY.md and docs/adr/ at the repo root, so at footprint none only CLAUDE.md, not the agents/ config, can redirect it. (3) The skills in the session came from the claude-plugins-official plugin 'mattpocock-skills 1.3.1', which differs from the pinned v1.3.1 sha 24fe0ef in 10 files (implement, tdd, to-tickets, code-review, setup...), so the session was not on the pinned toolkit (TASK-8). (4) grilling does not write the agreed design anywhere; it lived only in the transcript until copied into the idea doc. (5) TASK-5 is still unverified, since the session did not start in the workspace.

Correction: the owner started /grill-with-docs from TeensyPilot after misreading the chat instruction to start in the workspace. Root cause is that the start-folder rule lives nowhere but chat and nothing checks it.
<!-- SECTION:NOTES:END -->
