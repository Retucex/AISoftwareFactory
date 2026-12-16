---
id: TASK-112
title: 'Ask groma upstream: scanner pins drift, and one parse error empties a cpp scan'
status: To Do
assignee: []
created_date: '2026-12-16T21:36:27Z'
labels:
  - ready-for-human
dependencies: []
references:
  - TASK-105
ordinal: 130000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From TASK-105 (knowledge/research/tool-hands-on-checks.md, TeensyPilot run of 2026-12-16). 1) groma plugin add or groma scan sometimes rewrites @groma/scanner-csharp@0.2.3 to 0.2.4 in config.json unasked; ask whether exact pins are honoured and how to turn the update off. 2) @groma/scanner-cpp 0.1.1 produces nothing when one file fails to parse (an X-macro), and groma scan exits 0; ask for per-file skipping and a non-zero exit or a --strict flag. Publishing outside the repo, so the owner sends it.
<!-- SECTION:DESCRIPTION:END -->
