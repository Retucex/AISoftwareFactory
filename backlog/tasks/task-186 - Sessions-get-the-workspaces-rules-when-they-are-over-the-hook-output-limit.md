---
id: TASK-186
title: Sessions get the workspace's rules when they are over the hook output limit
status: Done
assignee: []
created_date: '2026-12-22T20:41:16Z'
updated_date: '2026-12-23T05:32:59Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies: []
references:
  - groma:hookcommand
documentation:
  - openspec/changes/archive/2026-12-23-work-from-any-folder/specs/hook/spec.md
  - openspec/changes/archive/2026-12-23-work-from-any-folder/proposal.md
modified_files:
  - adapters/claude-code/README.md
  - adapters/copilot/README.md
  - docs/distribution.md
  - docs/workflow.md
  - templates/workspace/CLAUDE.md
  - tools/factory/Factory.Cli/Commands/HookCommand.cs
  - tools/factory/Factory.Tests/AdapterTests.cs
  - tools/factory/Factory.Tests/MachineCommandTests.cs
priority: high
ordinal: 204000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. Claude Code replaces a hook output over 10,000 characters with a file path and a preview of up to 2,000, and does not ask the model to read the file. With today's workspace template, factory hook session-start prints 10,208 characters in a registered repo at none (measured 2026-12-22), so those sessions miss most of the rules and nothing says so. The template must also leave room for a person's own rules and for the factory work rule a later slice adds. Shortening it must drop no rule: each moves to a doc the template points at, or is said in fewer words.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of these requirements in the delta spec: Context within the output limit, Session start prints the workspace context
- [x] #2 A test renders the shipped template and checks that the hook's output in a repo at none is at most 9,000 characters, with and without --json (counting the additionalContext text)
- [x] #3 Every rule of the template before the change is still in it or in a doc it points at
- [x] #4 docs/distribution.md §5 says what the hook prints when the instructions do not fit
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Hook: `session-start` builds the whole context, and when it is over 10,000 characters prints the facts and an instruction to read the workspace's CLAUDE.md in place of its text. The count is of the text, so `--json` gives the same text.

Size, personal workspace, repo at none, 47-character workspace path: 8,274 characters, as text and as additionalContext. The template went from 9,730 to 7,799.

Where each rule of the old template is now (numbers unchanged, so references to them still hold; "shorter" = same rule, fewer words):

- Intro (what a workspace is, no product code): unchanged.
- 1 paths through the repo doc, footprint none, glossary, decisions, .git/info/exclude: rule 1, shorter. It now says tasks at none are on the board; the old text put "all" in targets/.
- 2 skills' config in targets/<repo>/agents/, never the product repo's: rule 2, shorter.
- 3 factory next first, as a plain command; in-progress before To Do: rule 3. The list of what the command prints is gone (its output shows it).
- 4 tasks on this board, repo label, CLI only, tasks before work, description and criterion, templates/task.md, close without asking, when to leave open: rule 4, shorter.
- 5 product output reads as the team's own: rule 5.
- 6 OKF docs, templates, factory index, relative links and callouts: rule 6, unchanged.
- 7 mark guesses until checked: rule 7, shorter.
- 8 nothing lasting only in chat or memory, where each thing goes: rule 8, shorter. Its pointer to workflow.md §2 is covered by the Toolkit section, which sends agents to that doc.
- 9 ask before irreversible actions: rule 9, unchanged.
- 10 index first, frontmatter before whole files: rule 10, shorter.
- 11 fast-lane test, Q: comment, needs-info, next task: rule 11, reordered.
- 12 Decisions: line and change:<name> in Related: rule 12. The `backlog decision edit <id> --context` command is in docs/conventions.md §5.1, which the rule names.
- 13 link review: rule 13, shorter.
- 14 map before code, which folder, element references, design.md links, factory map after a structural slice, the workspace's own map: rule 14, shorter.
- 15 record modified files, where it applies, repeat the list, done when complete: rule 15, shorter. The hint that `backlog task view` shows the list is gone.
- 16 playbook. In rule 16: read both before test, release and production work, where each lives, repo's wins, freedom per action, footprint and team rules win and the conflict is named, never stop for want of one, write down what the person says in the same session. In docs/workflow.md §1, which the rule says to read first: what the default is (tests, archive, production work as tasks, deploy and monitor nothing), ask where silent and offer to add the answer, repeated steps offered as a script or skill and written only on a yes, and the preference example with which playbook it goes in (added there; at none, always in the workspace).
- Start points: all six rows kept, two notes shorter.
- Toolkit: factory path, when to read workflow.md and conventions.md, templates, factory env fallback: kept, shorter.

Not run: the reference-task bench (conventions §7), which costs money.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
session-start names the workspace's CLAUDE.md instead of printing it when the context would pass 10,000 characters. The shipped template is 7,799 characters (was 9,730), so its output is about 8,270 and a test holds it to 9,000.
<!-- SECTION:FINAL_SUMMARY:END -->
