---
id: TASK-129
title: 'factory index checks specs'' Code: lines against the map'
status: Done
assignee: []
created_date: '2026-12-17T22:24:53Z'
updated_date: '2026-12-19T18:09:57Z'
labels:
  - build
  - spec-code-on-map
dependencies: []
references:
  - groma:indexcommand
  - knowledge/retros/2026-12-17-notices-session.md
  - groma:speccode
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - openspec/specs/index/spec.md
  - tools/factory/Factory.Cli/Backlog/FastLaneReview.cs
  - tools/factory/Factory.Cli/Backlog/SpecCode.cs
  - tools/factory/Factory.Cli/Commands/IndexCommand.cs
  - tools/factory/Factory.Cli/Work/WorkLoader.cs
  - tools/factory/Factory.Tests/LinkReviewTests.cs
  - tools/factory/Factory.Tests/SpecCodeTests.cs
priority: medium
ordinal: 147000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The links and view specs' Code: lines name groma:workgraph and groma:workloader, which are not on the toolkit's map; nothing reports it. Changes index's behaviour, so it needs an OpenSpec change before it is built (CLAUDE.md rule 9). Retrospective: knowledge/retros/2026-12-17-notices-session.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 an OpenSpec change is promoted and this task carries its label before it is built
- [x] #2 index warns when a spec's Code: line names an element the map does not hold
- [x] #3 factory index --review reads the same Code: line, and docs/conventions.md and docs/user-guide.md describe the warning
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory index warns, never failing under --check, about each element on a living spec's Code: line that its groma map does not hold, in the workspace's store and each targets/<repo>/ store. Elements whose map is missing or cannot be checked are not reported. index and index --review share one parser (SpecCode), which reads only the Code: line. Checked: 592 tests on the AOT build, and on this repo, where it warned about groma:speccode until factory map . ran. Index --check takes about 6 s here, up from about 4 s.
<!-- SECTION:FINAL_SUMMARY:END -->
