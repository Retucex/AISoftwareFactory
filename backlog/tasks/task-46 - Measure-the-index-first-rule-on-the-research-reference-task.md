---
id: TASK-46
title: Measure the index-first rule on the research reference task
status: In Progress
assignee: []
created_date: '2026-12-14T03:30:16Z'
updated_date: '2026-12-14T03:44:25Z'
labels:
  - benchmark
dependencies: []
documentation:
  - knowledge/research/writing-for-agents.md
priority: low
ordinal: 54000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Rule 10 of the workspace CLAUDE.md template (a48c6cc, TASK-26) says to read knowledge/index.md before doc bodies. One smoke trial showed no change: the research agent read the index in the same batch as every doc (13 whole reads, 1.9k avoidable tokens; median 10 before). Run the research task for 3 trials at the rule's commit and compare with benchmarks.md §4.5. If whole reads do not drop, try (a) the rule as a step with a completion criterion, or (b) a fixture knowledge base large enough that reading everything costs more than the index (more and longer docs), and measure each. Costs money: ask the owner before running more than one trial per task.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Research task measured for 3 trials with the index-first rule, results in docs/benchmarks.md
- [ ] #2 The rule is kept, reworded or dropped on that evidence, and writing-for-agents.md §4 says which
<!-- AC:END -->
