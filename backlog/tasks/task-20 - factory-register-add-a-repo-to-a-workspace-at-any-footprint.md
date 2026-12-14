---
id: TASK-20
title: 'factory register: add a repo to a workspace at any footprint'
status: Done
assignee: []
created_date: '2026-12-12T01:28:02Z'
updated_date: '2026-12-14T00:33:05Z'
labels:
  - build
dependencies: []
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
priority: high
ordinal: 28000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Script the hand steps from TASK-6.3 (brownfield finding 4): OpenSpec store, factory.yml entry, repos/ doc, agents/ docs from templates (tracker, triage labels, a new domain.md template for none, and a standards doc or an explicit 'none documented'), product glossary, .git/info/exclude entries. Settle targets/<repo> naming in conventions §2.3 first (finding 5).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory register suggests the default workspace from the machine list; the person chooses
- [x] #2 docs/user-guide.md updated (TASK-32)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
decision-6: write factory register in C#, after TASK-35 (skeleton) lands.

2026-12-13: built in C# (Commands/RegisterCommand.cs, Machine.cs), ported in the dispatcher. factory register [--workspace DIR | --yes] [--footprint none|specs|full] [--name ID] [--description TEXT] <repo>. Without --workspace it lists the machine's workspaces and asks (Enter = default, the first); --yes takes the default; no answer is refused. Name = folder name in lowercase kebab-case (conventions §2.3 now says so: one name for repos doc, targets/, store id and label). none: openspec store setup in targets/<id>, factory.yml stores entry, repos doc (resource = origin URL), targets/<id>/GLOSSARY.md and agents/ (issue-tracker, triage-labels, domain-none, standards stub: new templates), .groma in .git/info/exclude, factory index. specs: openspec init --tools none, GLOSSARY.md, docs/agents/ (no tracker doc) in the repo; full adds backlog init and a tracker doc; specs/full choices marked as a guess in the user guide. Refuses a repo already registered (by origin URL) in any machine workspace, never overwrites. 12 new xUnit tests with stub openspec/backlog (skip on Windows); 120 pass, also against the AOT binary. Smoke-tested with the real tools in a scratch HOME: doctor registers the new store. test.sh and VersionTests now use footprint as the unported example. Not done: the /factory-register skill.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory register adds a repo to a workspace at none, specs or full, suggesting the default workspace from the machine list; user guide and conventions §2.3 updated.
<!-- SECTION:FINAL_SUMMARY:END -->
