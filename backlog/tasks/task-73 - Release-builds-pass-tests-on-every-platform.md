---
id: TASK-73
title: Release builds pass tests on every platform
status: Done
assignee: []
created_date: '2026-12-15T22:03:18Z'
updated_date: '2026-12-15T22:56:11Z'
labels:
  - build
dependencies: []
priority: medium
ordinal: 81000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The 0.2.0 dry run (run 49656408181) failed on all six release builds: the AlmaLinux container has no node for the install tests; macOS temp paths resolve /var to /private/var; Windows cannot delete read-only .git objects in test cleanup, mixes path separators in tasks-md's test, and the session-folder test uses Unix paths. Blocks TASK-52.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The release workflow's dry run passes on all six platforms
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Dry run 49656408181 failures, by cause: (1) the AlmaLinux container had no node, which the install tests' stub npm needs: linux-deps.sh installs nodejs:22. (2) macOS temp is under a link (/var -> /private/var); git gives repo tops with links resolved, so Elsewhere and the guard hook computed a relative path that left the repo: both now resolve links with Paths.Real (a real bug for any workspace or repo under a linked folder). Init and tasks-md tests now expect resolved paths. (3) Windows: test cleanup clears git's read-only files; tasks-md's test builds its path with the OS separator; the session-folder test runs Unix cases on Unix and a C:\ case on Windows. Checked: dotnet test passes, also with TMPDIR under a symlink; the AlmaLinux build (linux-deps.sh + build.sh linux-x64) passes in docker. linux-x64's CI failure was a Docker Hub pull error.

Dry run 49659620019: all six pass except osx-arm64's BoardWatch test, which counted one late FSEvents reload from the folders' own creation (it passed in the first run). The test now counts from a settled baseline. macOS jobs needed a rerun: GitHub had no macOS runner capacity.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Release builds pass: run 49667794615 built, tested and published v0.2.0 (Linux; macOS and Windows paused at the owner's request, see TASK-41). Fixes: node in the AlmaLinux container, link-resolved paths in Elsewhere and the guard hook, portable tests, settled-baseline watcher test.
<!-- SECTION:FINAL_SUMMARY:END -->
