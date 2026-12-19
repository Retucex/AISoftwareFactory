---
id: TASK-159
title: The register tests never run the openspec on the person's PATH
status: To Do
assignee: []
created_date: '2026-12-19T16:28:38Z'
labels:
  - bug
  - ready-for-agent
dependencies: []
references:
  - tools/factory/Factory.Tests/RepoTestBase.cs
priority: low
ordinal: 177000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: a test fix, no requirement changes. On 2026-12-19, with the suite split over three test processes and the installed release on PATH (factory env), RegisterTests.The_tracker_doc_uses_the_workspace_task_prefix failed once: 'openspec list --all --json failed', with the real openspec's no_openspec_root error. These tests are meant to use only the stub openspec. The test passed alone and in three repeats of the same group of tests.

> [!question] Guess
> Under load, starting the just-written stub can fail (text file busy, while another thread's child process still holds it open for writing), and the lookup falls through to the next openspec on PATH.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The cause is confirmed or replaced by what was found, in the task's notes
- [ ] #2 The end-to-end tests cannot reach an openspec or backlog outside their own release folder, and fail naming the stub when it cannot start
- [ ] #3 The suite passes 10 times in a row with the installed release on PATH and three test processes at once
<!-- AC:END -->
