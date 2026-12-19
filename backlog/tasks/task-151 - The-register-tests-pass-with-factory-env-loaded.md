---
id: TASK-151
title: The register tests pass with factory env loaded
status: Done
assignee: []
created_date: '2026-12-18T04:29:07Z'
updated_date: '2026-12-19T17:42:32Z'
labels:
  - build
dependencies: []
priority: low
ordinal: 169000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RegisterTests.The_tracker_doc_uses_the_workspace_task_prefix fails every time when dotnet test runs in a shell with factory env loaded, and passes without it (seen 2026-12-17): the real openspec on PATH is used on a fixture store that has no openspec root. Keep the tests from reading the caller's PATH tools. Fast lane: no requirement changes.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 dotnet test passes in a shell with factory env loaded and in one without it
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixed by TASK-159, which found the same bug: the tests now run the CLI with a PATH that holds no factory tools. Verified 2026-12-19 at 51c70b3: dotnet test passes all 582 tests in a shell without factory env and in one with it loaded.
<!-- SECTION:FINAL_SUMMARY:END -->
