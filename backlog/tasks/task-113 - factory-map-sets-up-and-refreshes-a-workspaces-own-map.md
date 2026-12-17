---
id: TASK-113
title: factory map sets up and refreshes a workspace's own map
status: Done
assignee: []
created_date: '2026-12-17T00:10:47Z'
updated_date: '2026-12-17T16:46:22Z'
labels:
  - build
  - cli
  - groma-maps
dependencies: []
documentation:
  - openspec/changes/groma-maps/specs/map/spec.md
priority: low
ordinal: 131000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 6 of change groma-maps (decision-16). factory map with the workspace's root as its path sets up groma/ at the root when groma scanner discover recommends a scanner, with the pinned scanners, the automaticUpdates write and a first scan, and removes or restores the AGENTS.md groma init writes; with no scanner recommended it says the workspace has no code groma can scan and writes nothing. factory map with no repo also rescans the workspace's map when it has one. Index checks the workspace's map pins only when it exists. Then map this toolkit.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory map . at a workspace root sets up groma/ with pinned scanners and automaticUpdates false; end-to-end test with the groma stub
- [x] #2 No scanner recommended: says so, exits zero, writes nothing; tested
- [x] #3 factory map with no repo rescans the workspace's map when it exists; tested
- [x] #4 Index warns about an off-pin scanner in the workspace's map, and says nothing when there is no map; tested
- [x] #5 templates/workspace/CLAUDE.md rule 14 and docs/user-guide.md cover the workspace's map
- [x] #6 This toolkit's map set up with real groma and committed
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Done. factory map <workspace root> sets up groma/ there when discover recommends a scanner, else says there is no code and writes nothing; factory map with no repo rescans it; index warns about its off-pin scanners only when it exists.

Found on the real run: groma init writes its block to CLAUDE.md when the repo has one, not only AGENTS.md. The undo now restores or removes both files, for the workspace map and at footprint none (a none repo with a CLAUDE.md would have been left changed). Stub groma does the same; register test covers both files.

Toolkit map: 61 elements (factory CLI and tools/bench). tools/bench/tasks/ (fixture product code) is in the javascript scanner's exclude list. groma has no command to drop scanned elements, so the uncommitted map was rebuilt with groma init and plugin add before the pinned first scan. The csharp scanner reports 9 findings (unresolved Terminal.Gui types, partial methods from source generators): warnings, map still built.
<!-- SECTION:NOTES:END -->
