---
id: TASK-74
title: 'Trial a team tracker: GitHub Issues'
status: Done
assignee: []
created_date: '2026-12-15T22:24:13Z'
updated_date: '2026-12-21T18:17:09Z'
labels:
  - build
  - github-issues-bridge
dependencies: []
references:
  - knowledge/research/github-issues-trial.md
  - groma:registercommand
  - groma:rendered
  - groma:issuecommand
  - groma:githubbridge
documentation:
  - openspec/changes/archive/2026-12-21-github-issues-bridge/proposal.md
  - >-
    openspec/changes/archive/2026-12-21-github-issues-bridge/specs/bridges/spec.md
  - >-
    openspec/changes/archive/2026-12-21-github-issues-bridge/specs/register/spec.md
  - >-
    openspec/changes/archive/2026-12-21-github-issues-bridge/specs/refresh/spec.md
modified_files:
  - knowledge/research/github-issues-trial.md
  - templates/agents/issue-tracker-github.md
  - tools/factory/Factory.Cli/TeamTracker.cs
  - .github/workflows/ci-other-os.yml
  - .github/workflows/ci.yml
  - GLOSSARY.md
  - README.md
  - docs/conventions.md
  - docs/distribution.md
  - docs/user-guide.md
  - docs/workflow.md
  - skills/factory-register/SKILL.md
  - templates/repo.md
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Cli/Okf/Registry.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Rendered.cs
  - tools/factory/Factory.Cli/Repos.cs
  - tools/factory/Factory.Tests/MachineCommandTests.cs
  - tools/factory/Factory.Tests/RefreshTests.cs
  - tools/factory/Factory.Tests/RegisterTests.cs
  - docs/bridges.md
  - docs/benchmarks.md
  - CLAUDE.md
  - tools/factory/Factory.Cli/Commands/IssueCommand.cs
  - tools/factory/Factory.Cli/Trackers/IBridge.cs
  - tools/factory/Factory.Cli/Trackers/GitHubBridge.cs
  - tools/factory/Factory.Cli/Machine.cs
  - tools/factory/Factory.Tests/IssueTests.cs
priority: medium
ordinal: 82000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
First tracker trial, and the one the others reuse. Register a sandbox repo whose team tracks work in GitHub Issues, write its bridge (a C# class in the factory CLI, via gh), and give the skills a tracker doc for it so triage, to-tickets and implement read and close issues there while the working copy holds only ready-for-agent / ready-for-human. Bridges v1 are link only (conventions §2.6): the task holds the issue URL in references, and agents read live state through the tracker's CLI or API; nothing is synced. Read contract from knowledge/research/unified-work-view.md: given an issue URL, return its title, state and labels as JSON. Run it on a throwaway sandbox project, never a real team's tracker. Record what the bridge contract, factory register and the tracker docs had to change, so ADO and Jira start from it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory issue returns title, state and labels for an issue URL, and links it from a task's references
- [x] #2 factory register can set GitHub Issues as a repo's tracker, and the skills' tracker doc for it drives create, list, label, comment and close through gh
- [x] #3 One slice on the sandbox repo goes from an issue to a merged PR, with the issue's state owned by GitHub throughout
- [x] #4 Findings recorded: what changed in the bridge contract, register and docs, and what ADO and Jira trials should reuse
- [x] #5 The bridge also reads a PR URL: title, state (open, merged, closed), review state and the issues it links
- [x] #6 The slice's PR links its issue with a closing keyword (Fixes #n), so merging closes the issue in GitHub, not the factory
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: built all but the live slice, as change github-issues-bridge. Nothing was written to GitHub: the owner has not agreed to a sandbox repo yet, so criteria 3 and 6 wait for that.

Done: the GitHub bridge (issue and pull request), `factory register --tracker github [--tracker-project <host>/<owner>/<repo>]`, the GitHub tracker doc, refresh, docs, the factory-register skill. Checked with a fake gh, read-only on public cli/cli items, and once with the real openspec, backlog and groma in a throwaway workspace. Criterion 2 is ticked on that: the doc's write commands were checked against gh 2.108.0's help, not run. Criterion 4 stays open because the live slice will add to knowledge/research/github-issues-trial.md.

2026-12-20: the owner wants the toolkit's own code in C# (CLAUDE.md rule 11), so the bridge moved from a Node script to `factory issue <url>` (Trackers/GitHubBridge.cs, contract in docs/bridges.md); bridges/ is gone. Same fields and URL checks. All tests pass on the debug and AOT builds, and it read the public cli/cli items above again.

Steps for the live trial (each `gh` line that writes needs the owner's yes first):
1. Build this checkout (`dotnet publish tools/factory/Factory.Cli`) or install a release that has the change. Below, F is tools/factory/factory of that checkout.
2. Make the sandbox, private: `gh repo create <login>/factory-sandbox --private --add-readme --clone`. Then create the labels: `gh label create ready-for-agent --repo <login>/factory-sandbox`, and the same for ready-for-human, needs-triage, needs-info (wontfix and bug exist by default).
3. In a throwaway workspace (`F init <folder>`, then commit it): `F register --workspace <folder> --tracker github <path to factory-sandbox>`. Check that the project printed is github.com/<login>/factory-sandbox and `git -C <factory-sandbox> status --short` is empty.
4. Start an agent in that workspace with the sandbox added. Have it, from targets/factory-sandbox/agents/issue-tracker.md alone: create an issue for a small feature (a script that prints a greeting, with a test), list it, comment on it, add and remove a label, and run /triage on it until it is ready-for-agent.
5. Have it make the working copy (a task with --ref <issue URL>, labels factory-sandbox and ready-for-agent), then /implement it: assign the issue, branch, commit, push, and open a pull request whose description has `Fixes #<n>`.
6. Before merging, `F issue <PR URL>` must print "state":"open" and the issue's URL in `issues`; the same on the issue must print "state":"open".
7. The owner merges on GitHub. The bridge must then print "merged" for the pull request and "closed" for the issue, with no `gh issue close` run by anyone (criterion 6). `gh api repos/<login>/factory-sandbox/issues/<n>/timeline` shows what closed it. Only then does the agent close the working copy (criterion 3).
8. Second issue, rejected: close it with --reason "not planned", and archive its working copy.
9. Write what differed into the research note (its "Untested live" list), correct the tracker doc and contract, tick criteria 3, 4 and 6, and remove the Guess callout in docs/user-guide.md section 3.
10. Delete the sandbox repo and the workspace if the owner wants them gone.

2026-12-21: live slice run on the private Retucex/factory-sandbox: issue 1 to merged pull request 3, whose Fixes #1 closed the issue; issue 2 rejected. One session ran the doc's commands by hand; the skills and a fresh agent are still untested on this tracker (research note, section 6).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
GitHub Issues works as a repo's tracker: factory issue reads issues and pull requests, factory register --tracker github writes the tracker doc, and a live slice went from issue to merged pull request with GitHub closing the issue. Findings and what the next trackers reuse are in knowledge/research/github-issues-trial.md.
<!-- SECTION:FINAL_SUMMARY:END -->
