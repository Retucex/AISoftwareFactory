---
type: research
title: GitHub Issues as a repo's tracker (first bridge trial)
description: What the first tracker changed in the bridge contract, register and docs, and what the next trackers reuse.
status: stable
stage: research
tags: [bridges, github, issue-tracker, register]
repos: []
tasks: [TASK-74, TASK-75, TASK-76, TASK-77]
change: github-issues-bridge
stale_after: 2027-06-19
sources:
  - title: gh 2.108.0, its help and read-only calls on public issues and pull requests of cli/cli, run 2026-12-19
    resource: https://github.com/cli/cli
  - title: Live slice on a private throwaway repo (two issues, one pull request), gh 2.108.0, run 2026-12-21
  - title: Upstream's GitHub tracker doc (mattpocock-skills, setup-matt-pocock-skills/issue-tracker-github.md), at the pin in factory.lock.yml
    resource: https://github.com/mattpocock/skills
  - title: The read contract first proposed for bridges
    resource: unified-work-view.md
  - title: Team issue tracker is the system of record when it exists
    resource: ../../backlog/decisions/decision-1%20-%20Team-issue-tracker-is-the-system-of-record-when-it-exists.md
---

# GitHub Issues as a repo's tracker (first bridge trial)

## Question

What do the bridge contract, `factory register` and the skills' tracker doc need so that a team's GitHub issues own the status of its work? Which parts can Azure DevOps, Jira and GitLab reuse?

> [!note] Live slice done
> On 2026-12-21 one slice went from an issue to a merged pull request on a private throwaway repo, and a second issue was rejected. One session ran the tracker doc's commands by hand; "Still untested" lists what that leaves out.

## Findings

### 1. What was checked, and how

| Part | Checked by |
|---|---|
| Bridge (`factory issue`): issue, pull request, errors, refused URLs | Tests against a fake `gh`, and real reads of public `cli/cli` items: issue 15387 (closed, two labels), pull request 15389 (merged, approved, closes 15387), pull request 15276 (closes two issues), pull request 1 through its issue URL, a number that does not exist |
| `factory register --tracker github` and `factory refresh` | End-to-end tests, and one run with the real `openspec`, `backlog` and `groma` in a throwaway workspace |
| A task's link to its issue | The same throwaway workspace: `factory links` lists the issue URL in a task's references |
| Tracker doc: read and list commands | Run on `cli/cli` |
| Tracker doc: create, label, comment, assign, close as rejected, blocking, `Fixes` | The live slice |

### 2. What the bridge contract had to add

The contract proposed earlier was "given an issue URL, return title, state and labels as JSON" ([unified work view](unified-work-view.md) §3). It became the table in [docs/bridges.md](../../docs/bridges.md). What GitHub forced:

- **A `kind` field.** Issues and pull requests share one number space, and `gh issue view` on an issue URL answers for a pull request without an error. The reader must learn which it got.
- **The item's own `url`.** It can differ from the one given, for that reason.
- **The tool's words mapped to fixed ones.** `gh` gives `OPEN`, `MERGED`, and an empty string when no review is needed. An unknown word is an error, since a guess would read as a state the team never set.
- **A host check.** `gh` contacts whatever host a URL names: a read of `https://example.com/a/b/issues/1` reached that server. A URL comes from a task or an issue, which others may have written, so the bridge takes only `github.com` and `GH_HOST`.
- **A command of the CLI, not a script.** The first version was a Node script, `bridges/github/read.mjs`. The owner had it moved into the C# CLI on 2026-12-20: the toolkit's own code is C#, and a script in the release needed a release to fix as well. GitHub's details stay in one class behind an interface.
- **Finding `gh` on `PATH` only.** .NET also looks in the current folder when it starts a program by its bare name, and that folder may be anyone's repo.

### 3. What register and the docs had to change

- **Two keys in the repo doc.** `tracker:` says which tool, `tracker_project:` which project. The project cannot be derived each time: a fork's issues are upstream, and an SSH host alias in `origin` is no host.
- **A tool is a template.** Register and refresh accept any tool with a `templates/agents/issue-tracker-<tool>.md`, so the next tool needs no change there. Its bridge is a class in the CLI.
- **Refresh needed the key too.** It renders every `agents/` doc again, and without `tracker:` would have put the Backlog.md doc back over the GitHub one.
- **Not at `full`.** Decision-1 has a team tracker at `none` and `specs` only.
- **The doc has two halves.** The issue is public and owned by the team; the working copy is private and says where one's own work stands. Each operation says which of the two it touches. Questions for the person, fast-lane questions and maps stay on the working copy or the workspace's board, since a comment on the issue reaches the whole team.
- **Finding a working copy.** `backlog search` does not read a task's references (1.57.4), so the doc reads `references` in `backlog task list --json`.
- **Upstream's doc was not enough.** It has no working copy and no closing keyword, calls `gh api` for sub-issues and blocking that `gh` now has flags for, and lists pull requests with a field `gh 2.108.0` refuses (`authorAssociation`).

### 4. What the next trackers reuse

| Piece | Azure DevOps Boards | Jira | GitLab Issues |
|---|---|---|---|
| Contract and test layout | as it is | as it is | as it is |
| `--tracker`, `tracker:`, refresh | as it is | as it is | as it is |
| Tracker doc | the two halves, with its own commands | same | close to GitHub's |
| `tracker_project` | organisation and project: today's rule refuses the spaces ADO allows in names | host and project key: not in `origin`, so `--tracker-project` is always needed | `origin` works, nested groups included |
| State | workflow states, mapped by their category rather than name | same | `opened`, `closed` |
| Pull request | in Azure Repos | in another tool, so that tool's bridge reads it | merge request |
| Closing on merge | links a work item; whether the merge closes it is a setting | needs an integration, or a transition by hand | closing keywords |

> [!question] Guess
> The table rests on general knowledge of those tools, not on a check. Each trial settles its own column.

### 5. What the live slice showed

- **The merge closes the issue.** The pull request had `Fixes #1`; GitHub closed the issue two seconds after the merge and names the pull request as the closer. Nobody ran `gh issue close`. Until then the issue read `open`, while the working copy was `In Progress`.
- **Lists lag behind writes.** `gh issue list` with `--label` or `--search` goes through GitHub's search index. A label just added was missing from the filtered list for a few seconds, while the plain list and the issue itself had it. The tracker doc now says to check a change on the issue.
- **The pull request's link lags too.** `issues` was empty right after the pull request opened, and right on the next read, some 3 seconds later. The tracker doc and the contract now say so.
- **`closed` does not say why.** The bridge prints the same state for a finished and a rejected issue; GitHub has `stateReason` (`COMPLETED`, `NOT_PLANNED`). Nothing needs it yet, so the contract is unchanged. Trackers with several closed states will raise it again.
- **Register left the repo clean**, and took the project from `origin`. A body passed on standard input kept its `$HOME` and backticks.

### 6. Still untested

- An agent with no other context following the doc, and the skills themselves (`/triage`, `/factory-slice`, `/implement`) on a repo with this tracker.
- `gh issue close --reason completed`, GitHub Enterprise (`GH_HOST`), and a pull request in another repo than its issue.
- What the doc does when the pull request targets a branch that is not the default: the keyword then closes nothing at the merge.
- A repo with required reviews: `review` read `none` throughout.

> [!question] Guess
> Slices of an OpenSpec change stay private working copies, and become issues only when the person says so. A team that plans in issues may want each slice as a sub-issue. The live slice had no OpenSpec change, so it did not settle this.

## Recommendation

1. Reuse the live slice's order for each next tracker: create, comment, label, block, link a working copy, open the pull request, read both through the bridge before and after the merge, then reject a second issue. After each write, note whether the next read shows it.
2. Start GitLab, Azure DevOps and Jira from [docs/bridges.md](../../docs/bridges.md) "Adding a tool".
3. Settle in the first tracker with several closed states whether the contract needs a reason for `closed`.
4. Decide in the Azure DevOps trial whether `tracker_project` allows spaces (quoted in every command) or holds a URL-encoded name.
