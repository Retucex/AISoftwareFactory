---
id: TASK-146
title: >-
  factory usage reports how sessions start: start context, doc reads, first
  calls
status: Done
assignee: []
created_date: '2026-12-18T03:25:36Z'
updated_date: '2026-12-19T16:36:50Z'
labels:
  - usage-session-start
  - build
  - cli
dependencies:
  - TASK-149
modified_files:
  - docs/usage-report.md
  - docs/user-guide.md
  - openspec/changes/usage-session-start/specs/usage/spec.md
  - tools/factory/Factory.Cli/Commands/UsageCommand.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Usage/ClaudeCode/SessionLog.cs
  - tools/factory/Factory.Cli/Usage/ClaudeCode/SessionStarts.cs
  - tools/factory/Factory.Cli/Usage/UsageRow.cs
  - tools/factory/Factory.Cli/Usage/ShellDocReads.cs
  - tools/factory/Factory.Cli/Usage/StartRow.cs
  - tools/factory/Factory.Cli/Usage/StartsReport.cs
  - tools/factory/Factory.Cli/Usage/Tsv.cs
  - tools/factory/Factory.Tests/UsageStartsTests.cs
priority: low
ordinal: 164000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change usage-session-start (openspec/changes/usage-session-start/). Fast lane does not apply: it adds requirements to the new usage spec. Report, over a folder's sessions, each session's start context, doc reads (whole or by section) and first calls; see knowledge/research/session-load-audit.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory usage --starts reports start context, doc reads (whole or by section) and first calls for the last 20 sessions, with --sessions and --since
- [x] #2 the report format names no tool; the Claude Code adapter supplies the tool calls
- [x] #3 docs/usage-report.md describes it
- [x] #4 unit tests on recorded transcripts and an end-to-end test
- [x] #5 factory tasks-md usage-session-start run and factory index passes
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory usage --starts reports the newest 20 sessions of the folder (--sessions, --since): start context, first three tool calls, docs read whole or by section, then totals per doc. The Claude Code adapter writes tool-neutral start rows and the report reads only those, so --rows and --from-rows work with it. Shell doc reads come from ShellDocReads: it follows cd, pipes and heredocs, and cannot see docs named by a glob, a variable or a folder search. Reads whose result says the file is missing are left out. Checked with unit tests on transcript lines in Claude Code's recorded shape, end-to-end tests (also on the AOT build), and a run over this repo's own sessions.
<!-- SECTION:FINAL_SUMMARY:END -->
