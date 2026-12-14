---
id: TASK-55
title: >-
  Investigate a unified view over Backlog.md, OpenSpec, groma and external
  trackers
status: Done
assignee: []
created_date: '2026-12-14T19:55:03Z'
updated_date: '2026-12-14T19:59:41Z'
labels:
  - design
dependencies: []
ordinal: 63000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Look into a TUI or a locally served page that shows a workspace's related items in one place: Backlog.md tasks and decisions, OpenSpec specs and changes, groma maps, and possibly issues from a team's tracker (GitHub Issues, Azure DevOps), linked to each other (a task's change label, an issue URL in references, map tasks).

Prior art to check first: Backlog.md's own board and `backlog browser`, `openspec view`, boards/work.base (Obsidian Bases view, conventions §8), and the read-only joins `factory index` already makes through the tools' JSON output (workflow.md §4).

Constraints: it may update items, but every read and write goes through the owning tool's own commands (`backlog`, `openspec`, groma, the tracker's CLI or API), never by editing their files, so each tool stays the source of truth. External trackers go through bridges; bridges v1 are link only (conventions), so writing to a tracker would extend the bridge contract. Stack agnostic: a tracker is a pluggable source.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Options compared: TUI, local web page, extending backlog browser, Obsidian view; with their tradeoffs
- [x] #2 Which links between items can be resolved from today's data, and what is missing
- [x] #3 Findings written as a research doc in knowledge/research/, with a recommendation (build, extend or drop)
- [x] #4 Which updates each tool's commands support (status, labels, archive, ...), and which the view should offer
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Findings: knowledge/research/unified-work-view.md. Recommendation: extend, small. Add a read-only factory links <id> (text and --json) over the backlog and openspec JSON, close the cheap link gaps (decisions, groma tags), and keep each tool's own view. Drop the TUI, the web page and extending backlog browser for now; revisit the web page once the first bridge exists.
<!-- SECTION:NOTES:END -->
