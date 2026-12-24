---
updated_date: '2026-12-24T03:36:32Z'
id: decision-24
title: >-
  Each registered repo has its own board with a short task prefix, at every
  footprint
date: '2026-12-24T03:34:05Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The owner wants an ID to say what a task belongs to, which matters most in a workspace with many repos (2026-12-23). A workspace's board holds the tasks of all its repos at none and specs under one prefix, so PF-12 names no repo. Backlog.md allows one prefix per board: tested with 1.57.4, a task file with another prefix is not listed, viewed or edited, and changing `task_prefix` hides the older tasks. A board nested in `targets/<repo>/backlog/` works: its own numbers, new numbers that skip those used on other branches, and found from its subfolders.

### Related

- decision-4: holds, tasks stay in Backlog.md
- change:short-task-ids: builds this
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1. A task whose repo is known is `<SHORT>-<n>`; SHORT is the prefix of that repo's board, 1 to 5 letters, unique in the workspace.
2. Every registered repo has its own board: `targets/<repo>/backlog/` in the workspace at none and specs, `backlog/` in the repo at full. It holds the repo's tasks and decisions.
3. The workspace's board uses `TASK-<n>`, for tasks of unknown origin, of several repos, or global.
4. A board that already has tasks keeps its prefix. That includes this toolkit's own board, which stays `TASK-` (owner, 2026-12-23), and a board a team already had.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
An ID names its repo in chat, branches and commits. A footprint move carries a board whole, so numbers no longer change. Agents must run `backlog` in the right folder for each repo, which `factory work` and the tracker doc give. Decision numbers repeat across boards, so outside its repo a decision is named with it ("api's decision-1"), as at full today. A task whose repo becomes known later gets a new ID on that repo's board.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
A short per workspace with repos as labels: a small change, but the ID still names no repo. Several prefixes on one board: Backlog.md does not support it. Renaming this toolkit's tasks to ASF-<n>: about 300 commits and many docs cite the old IDs.
<!-- SECTION:ALTERNATIVES:END -->

