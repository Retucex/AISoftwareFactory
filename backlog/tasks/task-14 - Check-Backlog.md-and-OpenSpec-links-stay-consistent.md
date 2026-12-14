---
id: TASK-14
title: Check Backlog.md and OpenSpec links stay consistent
status: Done
assignee: []
created_date: '2026-12-12T01:06:06Z'
updated_date: '2026-12-14T01:17:07Z'
labels:
  - build
dependencies: []
references:
  - docs/workflow.md
  - docs/conventions.md
  - tools/factory/factory
priority: low
ordinal: 22000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Nothing keeps Backlog.md tasks and OpenSpec changes consistent today; they are joined only by the <change-name> label (workflow.md §2, §4). Add a check that catches two drifts: (1) a change-name label on a task that names no active or archived OpenSpec change (typo or rename); (2) an OpenSpec change archived while slice tasks labelled with it are still open. Decide whether it lives in factory doctor or the index script (TASK-1). Report only; never edit either tool's files (conventions.md §1 rule 4).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A task labelled with a change name that matches no active or archived OpenSpec change is reported
- [x] #2 An archived OpenSpec change that still has open slice tasks is reported
- [x] #3 The check reads both tools through their CLIs only
- [x] #4 Where the check lives is recorded and documented in workflow.md
- [x] #5 Tests cover both drift cases and a clean case
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory index now runs a link check (Factory.Cli/Backlog/LinkCheck.cs) after the docs: through backlog task list --json, backlog config get, and openspec list --all --json in the workspace's store and each targets/<repo>/ store, it reports (1) a label naming no change (active or archived), repo, workflow label or configured board label, one line per label with the nearest change suggested, and (2) an archived change with slice tasks not Done. Warnings normally, failures with --check; skipped with a warning if a tool is missing; tasks of footprint-specs repos skipped (no path). Lives in index, not doctor: it checks workspace content. Documented in workflow.md §4 and conventions.md §4. This board's free labels are now listed in backlog/config.yml (Backlog.md allows only hand edits there). 158 tests pass on the JIT and AOT builds.
<!-- SECTION:FINAL_SUMMARY:END -->
