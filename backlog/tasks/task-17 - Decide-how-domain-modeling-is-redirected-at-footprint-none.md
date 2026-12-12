---
id: TASK-17
title: Decide how domain-modeling is redirected at footprint none
status: To Do
assignee: []
created_date: '2026-12-12T01:28:01Z'
updated_date: '2026-12-12T01:39:53Z'
labels:
  - decision
dependencies:
  - TASK-13
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
priority: medium
ordinal: 25000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
domain-modeling hard-codes GLOSSARY.md and docs/adr/ at the repo root and ignores agents/domain.md, so at none it writes into the product repo (brownfield finding 1). Options: patch it in the adapter, wrap it, or rely on the session-start answer from TASK-13.
<!-- SECTION:DESCRIPTION:END -->
