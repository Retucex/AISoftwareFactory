---
id: TASK-6.2
title: Create a personal workspace by hand
status: Done
assignee: []
created_date: '2026-12-11T16:03:06Z'
updated_date: '2026-12-11T21:35:06Z'
labels:
  - build
  - ready-for-human
dependencies:
  - TASK-6.1
documentation:
  - docs/conventions.md
parent_task_id: TASK-6
ordinal: 14000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
factory init does not exist yet, so build the layout in docs/conventions.md §2.3 by hand: factory.yml (kind personal), GLOSSARY.md, knowledge/ (ideas, research, questions, repos), backlog/ (backlog init), CLAUDE.md. The owner picks its location and whether it gets a private remote.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory doctor and factory index pass in the workspace
- [x] #2 Each hand step is listed as input for factory init
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Workspace at ~/source/repos/personal-factory, local git only (owner's choice). Hand steps, as input for factory init: (1) mkdir + git init -b main; (2) backlog init <name> --defaults --integration-mode none --auto-open-browser false --include-remote false (--agent-instructions none is rejected together with --integration-mode none); (3) factory.yml with kind, toolkit, stores: []; (4) GLOSSARY.md with type: glossary frontmatter; (5) knowledge/{ideas,research,questions,repos}/ and targets/, with .gitkeep so git keeps them; (6) CLAUDE.md with the workspace rules; (7) factory index to create knowledge/index.md; (8) factory doctor --check. Friction: the release folder ships only the lockfile and tools/factory, not docs/ or templates/, so the workspace CLAUDE.md has to point at the toolkit checkout by absolute path, which breaks when the checkout moves or is absent.
<!-- SECTION:NOTES:END -->
