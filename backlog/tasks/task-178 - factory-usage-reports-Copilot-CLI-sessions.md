---
id: TASK-178
title: factory usage reports Copilot CLI sessions
status: To Do
assignee: []
created_date: '2026-12-21T20:06:01Z'
labels:
  - build
  - ready-for-agent
  - copilot-adapter
dependencies: []
documentation:
  - openspec/changes/copilot-adapter/specs/copilot-adapter/spec.md
  - docs/usage-report.md
priority: medium
ordinal: 196000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change copilot-adapter. Someone who works in Copilot CLI cannot see what a session cost: factory usage reads only Claude Code's logs. Copilot writes a session.usage_record per model call in ~/.copilot/session-state/<id>/events.jsonl; its fields are in knowledge/research/copilot-cli-adapter.md. inputTokens seems to include the cached part: confirm it on a real session first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 An end-to-end test covers the usage scenario of the delta spec, on a log written by the real Copilot CLI
- [ ] #2 docs/usage-report.md describes the Copilot adapter and the user guide's table names it
<!-- AC:END -->
