---
id: TASK-57
title: 'Spike: Terminal.Gui under the factory''s native AOT build'
status: To Do
assignee: []
created_date: '2026-12-14T20:24:52Z'
labels:
  - design
  - cli
  - ready-for-agent
dependencies: []
references:
  - knowledge/research/unified-work-view.md
priority: high
ordinal: 65000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
decision-11 picks Terminal.Gui v2 (still beta) for the work view. Check it fits the factory's AOT build before building on it. Throwaway code; the result goes into the research doc.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A minimal Terminal.Gui window publishes with the factory's settings (Directory.Build.props, trim warnings as errors) on linux-x64, or the blockers are listed
- [ ] #2 Binary size with and without Terminal.Gui measured
- [ ] #3 Recommendation written: TUI in the factory binary (a ported command) or a second binary, and which Terminal.Gui version to pin
- [ ] #4 Findings added to knowledge/research/unified-work-view.md
<!-- AC:END -->
