---
id: TASK-146
title: >-
  factory usage reports how sessions start: start context, doc reads, first
  calls
status: To Do
assignee: []
created_date: '2026-12-18T03:25:36Z'
labels: []
dependencies: []
priority: low
ordinal: 164000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Make the TASK-141 audit repeatable in one command. Over a workspace's agent sessions, report each session's start context (input tokens of the first model call), which docs it read and whether whole or by section, and its first tool calls. See knowledge/research/session-load-audit.md. This adds a requirement to factory usage, so promote a change before building (rule 9).
<!-- SECTION:DESCRIPTION:END -->
