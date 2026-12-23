---
id: TASK-186
title: Sessions get the workspace's rules when they are over the hook output limit
status: In Progress
assignee: []
created_date: '2026-12-22T20:41:16Z'
updated_date: '2026-12-23T04:59:29Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies: []
references:
  - groma:hookcommand
documentation:
  - openspec/changes/work-from-any-folder/specs/hook/spec.md
  - openspec/changes/work-from-any-folder/proposal.md
priority: high
ordinal: 204000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. Claude Code replaces a hook output over 10,000 characters with a file path and a preview of up to 2,000, and does not ask the model to read the file. With today's workspace template, factory hook session-start prints 10,208 characters in a registered repo at none (measured 2026-12-22), so those sessions miss most of the rules and nothing says so. The template must also leave room for a person's own rules and for the factory work rule a later slice adds. Shortening it must drop no rule: each moves to a doc the template points at, or is said in fewer words.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of these requirements in the delta spec: Context within the output limit, Session start prints the workspace context
- [ ] #2 A test renders the shipped template and checks that the hook's output in a repo at none is at most 9,000 characters, with and without --json (counting the additionalContext text)
- [ ] #3 Every rule of the template before the change is still in it or in a doc it points at
- [ ] #4 docs/distribution.md §5 says what the hook prints when the instructions do not fit
<!-- AC:END -->
