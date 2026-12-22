---
id: TASK-178
title: factory usage reports Copilot CLI sessions
status: Done
assignee:
  - '@claude'
created_date: '2026-12-21T20:06:01Z'
updated_date: '2026-12-22T01:53:47Z'
labels:
  - build
  - ready-for-agent
  - copilot-adapter
dependencies: []
documentation:
  - docs/usage-report.md
  - >-
    openspec/changes/archive/2026-12-21-copilot-adapter/specs/copilot-adapter/spec.md
modified_files:
  - tools/factory/Factory.Cli/Usage/CopilotCli/CopilotLog.cs
  - tools/factory/Factory.Cli/Usage/TaskMarks.cs
  - tools/factory/Factory.Cli/Usage/LogJson.cs
  - tools/factory/Factory.Cli/Usage/SessionUsage.cs
  - tools/factory/Factory.Cli/Usage/UsageReport.cs
  - tools/factory/Factory.Cli/Usage/ClaudeCode/SessionLog.cs
  - tools/factory/Factory.Cli/Usage/ClaudeCode/SessionStarts.cs
  - tools/factory/Factory.Cli/Commands/UsageCommand.cs
  - tools/factory/Factory.Cli/Commands/CopilotAdapter.cs
  - tools/factory/Factory.Tests/UsageCopilotTests.cs
  - tools/factory/Factory.Tests/Fixtures/copilot-cli-1.0.129.events.jsonl
  - docs/usage-report.md
  - docs/user-guide.md
  - adapters/copilot/README.md
  - knowledge/research/copilot-cli-adapter.md
priority: medium
ordinal: 196000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change copilot-adapter. Someone who works in Copilot CLI cannot see what a session cost: factory usage reads only Claude Code's logs. Copilot writes a session.usage_record per model call in ~/.copilot/session-state/<id>/events.jsonl; its fields are in knowledge/research/copilot-cli-adapter.md. inputTokens seems to include the cached part: confirm it on a real session first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An end-to-end test covers the usage scenario of the delta spec, on a log written by the real Copilot CLI
- [x] #2 docs/usage-report.md describes the Copilot adapter and the user guide's table names it
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
inputTokens includes the cache reads and writes: the event schema shipped with Copilot CLI 1.0.129 says so, and the totals of 14 real sessions fit it. The fixture was logged by the real CLI on a mock model, with a subagent and a task. No real-model session on 1.0.129 was run (it uses the owner's quota). With no session named, factory usage takes the folder's newest, whichever tool ran it. --starts still reads Claude Code only.
<!-- SECTION:NOTES:END -->
