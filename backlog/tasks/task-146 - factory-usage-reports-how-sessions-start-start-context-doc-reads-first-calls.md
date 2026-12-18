---
id: TASK-146
title: >-
  factory usage reports how sessions start: start context, doc reads, first
  calls
status: To Do
assignee: []
created_date: '2026-12-18T03:25:36Z'
updated_date: '2026-12-18T03:35:20Z'
labels:
  - usage-session-start
  - build
  - cli
dependencies:
  - TASK-149
priority: low
ordinal: 164000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change usage-session-start (openspec/changes/usage-session-start/). Fast lane does not apply: it adds requirements to the new usage spec. Report, over a folder's sessions, each session's start context, doc reads (whole or by section) and first calls; see knowledge/research/session-load-audit.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory usage --starts reports start context, doc reads (whole or by section) and first calls for the last 20 sessions, with --sessions and --since
- [ ] #2 the report format names no tool; the Claude Code adapter supplies the tool calls
- [ ] #3 docs/usage-report.md describes it
- [ ] #4 unit tests on recorded transcripts and an end-to-end test
- [ ] #5 factory tasks-md usage-session-start run and factory index passes
<!-- AC:END -->
