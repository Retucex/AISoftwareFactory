---
id: TASK-17
title: Decide how domain-modeling is redirected at footprint none
status: Done
assignee: []
created_date: '2026-12-12T01:28:01Z'
updated_date: '2026-12-14T01:19:05Z'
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

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Decided (decision-9, owner's choice): tell the agent, don't patch the skill. The session-start hook, for a repo at none, now names the glossary path (workspace targets/<repo>/GLOSSARY.md) and says each ADR becomes a backlog decision; the workspace CLAUDE.md template rule 1 says the same. The guard (TASK-8) stays the backstop. Hook test covers the new line.
<!-- SECTION:FINAL_SUMMARY:END -->
