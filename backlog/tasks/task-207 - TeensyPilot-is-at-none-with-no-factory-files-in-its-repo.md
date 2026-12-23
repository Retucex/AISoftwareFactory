---
id: TASK-207
title: TeensyPilot is at none, with no factory files in its repo
status: Done
assignee: []
created_date: '2026-12-23T04:56:34Z'
updated_date: '2026-12-23T20:55:47Z'
labels:
  - ready-for-human
  - move-footprint
dependencies:
  - TASK-204
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
  - >-
    openspec/changes/archive/2026-12-23-move-footprint/specs/footprint-move/spec.md
  - openspec/changes/archive/2026-12-23-move-footprint/proposal.md
priority: medium
ordinal: 225000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint, and the command's first real use. The owner wants product repos free of factory files, and TeensyPilot holds its board, specs, glossary, map and docs/agents/. It has 13 finished tasks, one decision and no open task (2026-12-22). The owner reviews and merges the pull request. personal-factory is on toolkit 0.3.0 and is refreshed first.

> [!question] Guess
> personal-factory runs an installed release, so this probably waits for one that has the command.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 personal-factory is on a toolkit version that has the command, and factory refresh --check passes there
- [x] #2 After the merge, the default branch of TeensyPilot has no backlog/, openspec/, groma/, GLOSSARY.md or docs/agents/, and its code is unchanged
- [x] #3 In personal-factory, factory doctor and factory index --check pass, and the repo doc says footprint: none and names the commit that holds the old board
- [x] #4 What the move got wrong is on this board as tasks, or the task notes say nothing did
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-23: rehearsed on scratch copies of personal-factory and TeensyPilot with this checkout's build; nothing real was moved. It waits for a release: the published 0.7.0 answers that footprint is not built yet.

- Refresh from 0.3.0 leaves one conflict, in CLAUDE.md. The only edit of the workspace's own is the end of rule 9 (the workspace stays local, with no remote: commit, do not push); keep it and take the template for the rest. factory refresh --check then passes.
- The move stops for docs/agents/domain.md and issue-tracker.md on origin/master. The differences are older template text, no edits by a person; the owner answers in a terminal.
- After accepting: 74 files leave the repo and nothing else changes, the move starts from origin/master (98a514b) whatever branch the checkout is on, decision-1 stays decision-1, and factory index --check passes. factory doctor failed only on the Claude Code skills, registered from 0.5.0: run factory adapter claude-code after installing the release.
- Got wrong: the repo doc's description and its list of places still say full (a task of its own). Fix those lines by hand in the real move.
- For another rehearsal: isolate XDG_DATA_HOME for openspec too, since the move registers the store on the machine.

2026-12-23: v0.8.0 released and installed; personal-factory upgraded to it, refresh --check passes. The owner ran the real move and accepted the two docs/agents edits. The workspace side is committed, with the repo doc's stale lines fixed by hand; doctor and index --check pass there, footprint is none and the old board's commit is 98a514b. In TeensyPilot the removal is uncommitted on branch factory-footprint-none: 74 factory files deleted, nothing else.

Left: commit, push and pull request in TeensyPilot (ask the owner first), the owner's merge, then check the default branch (criterion 2) and run doctor and index --check once more.

Got wrong: only what TASK-208 describes. A knowledge doc that names the repo's GLOSSARY.md and board in prose also went stale (an idea doc, fixed by hand).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
TeensyPilot is at footprint none. Pull request 5 there was merged (e5aaae7): master has no factory files, and nothing else differs from 98a514b. In personal-factory, on toolkit 0.8.0, factory doctor and factory index --check pass. What the move got wrong is TASK-208.
<!-- SECTION:FINAL_SUMMARY:END -->
