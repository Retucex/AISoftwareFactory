---
id: TASK-219
title: The tests pass on macOS and Windows, so 0.9.0 can be released
status: Done
assignee: []
created_date: '2027-01-01T16:15:35Z'
updated_date: '2027-01-01T16:31:39Z'
labels:
  - ready-for-agent
  - build
dependencies: []
modified_files:
  - tools/factory/Factory.Tests/ViewAppTests.cs
  - templates/workspace/CLAUDE.md
priority: high
ordinal: 237000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: a test fix and shorter template text, no requirement changes. Release run 53162482845 stopped on two tests. On Windows the test screen goes back to the console's size, so the test that resizes it never sees a narrow list. On macOS, whose temp paths are longer, the instructions a session starts with come to 9003 characters of the 9000 the test allows; ci-other-os has failed on it since 2026-12-24.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 ci-other-os passes on main
- [x] #2 The shipped session instructions leave room for a longer path than macOS's temp folder
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
ci-other-os run 53164596131 and release run 53164594941 passed on every platform; 0.9.0 is published. The shipped instructions are 57 characters shorter.
<!-- SECTION:FINAL_SUMMARY:END -->
