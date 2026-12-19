---
id: TASK-159
title: The register tests never run the openspec on the person's PATH
status: Done
assignee: []
created_date: '2026-12-19T16:28:38Z'
updated_date: '2026-12-19T17:34:58Z'
labels:
  - bug
  - ready-for-agent
dependencies: []
references:
  - tools/factory/Factory.Tests/RepoTestBase.cs
modified_files:
  - tools/factory/Factory.Tests/DecisionLinksTests.cs
  - tools/factory/Factory.Tests/FactoryRun.cs
  - tools/factory/Factory.Tests/LinkCheckTests.cs
  - tools/factory/Factory.Tests/LinkReviewTests.cs
  - tools/factory/Factory.Tests/LinksTests.cs
  - tools/factory/Factory.Tests/MachineCommandTests.cs
  - tools/factory/Factory.Tests/RegisterTests.cs
  - tools/factory/Factory.Tests/RetrospectiveTests.cs
  - tools/factory/Factory.Tests/ToolFreePath.cs
priority: low
ordinal: 177000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: a test fix, no requirement changes. On 2026-12-19, with the installed release on PATH (factory env), RegisterTests.The_tracker_doc_uses_the_workspace_task_prefix failed: 'openspec list --all --json failed', with the real openspec's no_openspec_root error. These tests are meant to use only the stub openspec.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The cause is confirmed or replaced by what was found, in the task's notes
- [x] #2 The end-to-end tests cannot reach an openspec or backlog outside their own release folder, and fail naming the stub when it cannot start
- [x] #3 The suite passes 10 times in a row with the installed release on PATH and three test processes at once
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Cause, confirmed 2026-12-19: not load. The link check finds its tools on PATH before the release folder (LinkCheck.Find), so with the release on PATH it ran the real openspec and backlog in place of the stubs. The test failed every time with the release on PATH and passed every time without it; the earlier repeats that passed ran without it. This replaces the first guess (a stub that could not start under load).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Every test now runs the CLI with a PATH that holds no backlog, openspec, groma or factory (ToolFreePath, set in FactoryRun). A folder that also holds other programs, such as /usr/bin with a global npm install, is replaced by links to the rest of it. Tests for that, and for a stub that cannot start being named. All 582 tests passed 10 times in a row with the release on PATH, as three test processes at once.
<!-- SECTION:FINAL_SUMMARY:END -->
