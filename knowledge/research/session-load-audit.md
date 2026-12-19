---
type: research
title: What a fresh session loads and how agents find their way (TASK-141)
description: Start context of 63 sessions, what fills it, how agents read docs and find items, and where to save.
status: stable
stage: research
tags: [workflow, context, tokens, retrospective]
repos: []
stale_after: 2027-03-17
sources:
  - title: TASK-141, the audit this answers
    resource: ../../backlog/tasks/task-141%20-%20Audit-what-a-fresh-session-loads-and-how-agents-navigate-the-docs.md
  - title: What one small session loaded and did (TASK-143), the first sample
    resource: session-load-task-143.md
  - title: Benchmarking the factory and token usage
    resource: benchmarking-token-usage.md
  - title: factory usage report
    resource: ../../docs/usage-report.md
---

## Question

What does an agent have in context when a session starts in this repo, how does it then find its way through the docs, and where can tokens or steps be saved?

> [!note] Method
> On 2026-12-17 the owner cleared the context and asked "what's loaded?" (session `3a7d6745`). The agent's answer is the qualitative sample. The numbers come from a throwaway script over the 63 main-session transcripts Claude Code keeps for this repo on the desktop (subagent turns left out):
> - **Start context:** the input tokens of each session's first model call (fresh + cache write + cache read).
> - **Doc reads:** `Read` calls, plus shell segments that start with `cat`, `head`, `tail`, `sed -n` or `awk` and name a `.md` file. A read counts as partial when it has an offset or limit, or goes through `sed -n`, `head`, `tail` or `grep`.
>
> All of this is about the Claude Code harness on one machine. Another harness loads other things.

## Findings

### Start context is about 37.5k tokens, and the repo's share is about 5%

| Measure | Value |
|---|---|
| First-call input, median of 62 sessions | 37.2k tokens (range 37.2k to 38.3k) |
| This session | 37.5k tokens |
| `CLAUDE.md` | 7,258 bytes, about 1.8k tokens |
| Read from cache on the first call | 16.6k to 19.0k |
| Written to cache on the first call | 18.5k to 21.3k |

The size barely moves between sessions, so nearly all of it is fixed. In this session it held:

| Source | Used for repo work? |
|---|---|
| Harness instructions (tools, permissions, safety, memory rules, git attribution) | Partly |
| Full tool schemas, plus about 110 deferred tool names (Gmail, Docs, Artifacts, scheduling) | Only shell, file and agent tools |
| Connector instructions (Artifacts, Docs: several paragraphs each; Gmail, easel: one line) | No |
| About 40 skill descriptions: the pinned `mattpocock-skills:*`, review, document formats (docx, pdf, pptx, xlsx), widgets, browser | Rarely: mattpocock skills, `code-review` |
| Agent type descriptions | Rarely |
| Project `CLAUDE.md` | Yes |
| Git snapshot (branch, status, last five commits) | Yes |
| Memory | Folder instructions only. No `MEMORY.md` index loaded: the folder is empty since TASK-144 |
| Factory hook output | None. Expected: the session hook prints only in a product repo that a workspace's `knowledge/repos/` lists, and this repo lists none |

> [!question] Guess
> The cache split suggests a shared prefix of about 17k to 19k tokens (the harness's own prompt) and a per-session part of about 19k (tools, connectors, skills, `CLAUDE.md`, git snapshot). Only a session with connectors turned off would show how much of the per-session part is connectors and skills.

None of the files `CLAUDE.md` links to is loaded at start. That works: they are read when a task needs them (next section).

### Agents read docs by section, not whole

Docs read in the most sessions (63 in all):

| Doc | Size | Sessions | Whole reads | Partial reads |
|---|---|---|---|---|
| `docs/conventions.md` | 24.9 KB | 26 | 2 | 122 |
| `docs/workflow.md` | 18.2 KB | 25 | 2 | 94 |
| `docs/user-guide.md` | 31.9 KB | 20 | 2 | 90 |
| `docs/distribution.md` | 18.4 KB | 18 | 4 | 68 |
| `GLOSSARY.md` | 4.7 KB | 11 | 8 | 47 |
| `README.md` | 6.2 KB | 8 | 3 | 51 |
| `templates/research.md` | small | 10 | | |
| `knowledge/index.md` | 4.6 KB | 7 | | |

Agents grep for a word or heading and read a few lines around it, as conventions §6 asks. The large docs are almost never read whole, so splitting them would save little. What a grep-first agent pays for is rounds: one call to find the section, a second to read it.

### Resuming works

Of the 21 sessions that opened with "continue", 19 ran a status command (`factory next`, `backlog task list` or the board) as their first tool call, one as its fourth, and one never. Rule 4 is followed.

### The knowledge index is seldom the starting point

Conventions §6 says to start from `knowledge/index.md`, but only 7 sessions read it. `CLAUDE.md` names `knowledge/` without naming the index. Sessions that needed earlier research mostly reached it by grep or a link from a task.

### Memory and hooks add nothing here

Memory is empty on this machine after TASK-144, and its rules now live in `CLAUDE.md`. No hook output is expected in this repo (see the table above). So the start context is harness plus `CLAUDE.md` plus git, and only `CLAUDE.md` is the factory's to change.

### Start points other than a task

How the sessions began, from the owner's first message and the agent's first calls:

| Given | Sessions | What the agent did first | Shorter path |
|---|---|---|---|
| `continue`, "what's next" | 22 | `factory next` | Already short |
| A task ("start task-24", "do task 61") | 14 | `backlog task view`, often with `factory next` | Already short |
| A change ("finish the link-review change") | 1 | `factory next`, then `ls openspec/changes/` and `cat` its proposal | `factory links change:<name>` lists its specs and tasks with the command to open each |
| A research doc by name | 1 | `grep -rl` over `knowledge/` and `backlog/` for the file | `knowledge/index.md`, or `factory links <path>` |
| A task by description ("the task where we test your context") | 1 | `grep -ril` over `backlog/tasks` | `backlog search <words> --plain` |
| A new idea | 2 | `ls templates knowledge`, then the idea template and workflow §2 | Already short once the template is known |
| A question about the toolkit ("how do we handle specs in brownfield?") | 6 | `grep -rli` over the whole repo | `knowledge/index.md` first, then grep |
| A question about CLI code (groma scanners, view keys) | 3 | `grep` or `ls` in `Factory.Cli` | `groma view --plain`, as `CLAUDE.md` already asks |

Across all 63 sessions:

- `grep` over `backlog/tasks` ran in 26 sessions and `grep` over `knowledge/` in 30. `backlog search` ran in only 5.
- `factory links` ran in 29 sessions, but mostly to check links after an edit, not to start from an item.
- The shell does nearly all reading: 2,419 shell calls against 19 `Read` calls.
- `factory next` lists tasks only. A change in flight shows up only through its tasks, and the link from a change to its tasks is `factory links change:<name>`.
- `factory links <path>` on `session-load-task-143.md` says "No linked items" although the doc names TASK-141 and TASK-143 in its `sources:`. Links come from Related lists, not sources, so a research doc is a dead end for this command unless its tasks link it back.

So a non-task start costs one to three rounds of `ls` and grep, where one command would do. `CLAUDE.md` named only the task path (rule 4).

## Recommendation

Owner decisions, 2026-12-17:

1. **Rejected: turning off connectors and skills.** The aim is to keep the factory's own share small, not to tune what the harness and the user's connectors load.
2. **Agreed: don't trim `CLAUDE.md` for size.** At about 1.8k tokens it is about 5% of the start, and it is the part that gets used.
3. **Agreed: tell agents where to start.** Done as a "Start points" table in `CLAUDE.md`: what to run when given nothing, a task, a change, a decision or doc, a topic, the CLI's code, or a question about the rules. It costs about 300 tokens. Measure the doc reads and first calls again some weeks later.
4. **Agreed: keep the large docs whole.** Agents already read them by section.
5. **Agreed: make the measurement repeatable** as a `factory usage` option (start context per session, doc reads per session, first calls). It adds a requirement, so it needs a change first (rule 9).

Grilled with the owner on 2026-12-17; the open points became four changes, built in this order:

| Change | Slices | What it does |
|---|---|---|
| `links-cites` | TASK-147 | A doc's `sources:` that resolve to workspace items become one-way cites links in `links`, `view` and `index`; defined in conventions §5 |
| `next-archive-ready` | TASK-148 | `factory next` lists changes ready to archive (index's rule) and changes with no slices yet |
| `start-points-template` | TASK-149 | The workspace `CLAUDE.md` template gets the start-points table (amends `init`); not in hook output |
| `usage-session-start` | TASK-146, TASK-150 | A `usage` spec (baseline plus `factory usage --starts`, last 20 sessions by default); then a measurement against this baseline |

Also settled: "start point" is not a glossary term; no backlog decision for any of these, as none is hard to reverse; connectors are out of scope.

## Second measurement, 2026-12-19 (TASK-150)

The 20 newest sessions of this repo, all started after its `CLAUDE.md` got the start-points table (23c683e, 2026-12-18 03:25 UTC), against the 63 sessions above. From `tools/factory/factory usage --starts --sessions 20`; the rows about commands come from a throwaway script over the same transcripts. The sample includes the session that measured it, read after its first few calls, and one test prompt that forbade tools.

**Starts without a task number now go straight to the item.**

| Given | Baseline | Now |
|---|---|---|
| A change by name | 1 session: `factory next`, then `ls` and `cat` in `openspec/changes/` | 5 sessions; 4 ran `factory links change:<name>` in their first call, 1 listed `openspec/changes/` and read from there |
| A topic ("work on notices") | `grep` over `backlog/tasks` or `knowledge/` | 1 session: `backlog search` in its first call |
| A bug or question about CLI code | `grep` or `ls` in `Factory.Cli` | Still `grep` first in the one bug report; `groma view` came later or not at all |

**Commands used anywhere in the session.**

| Command | Baseline (63) | Now (20) |
|---|---|---|
| `backlog search` | 5 (8%) | 13 (65%) |
| `factory links` | 29 (46%) | 12 (60%); in the first three calls in 6 |
| `grep` over `backlog/tasks` | 26 (41%) | 8 (40%) |
| `grep` over `knowledge/` | 30 (48%) | 11 (55%) |
| reading `knowledge/index.md` | 7 (11%) | 1 (5%) |
| `groma view` | not counted | 12 (60%) |

**Doc reads look the same.** The same four docs lead, still read by section: `docs/conventions.md` in 16 sessions (2 whole reads, 47 by section), `docs/workflow.md` 16 (4, 34), `docs/user-guide.md` 15 (1, 66), `README.md` 11 (0, 25). A larger share of sessions opens each of them than before (conventions: 80% against 41%).

**Start context** is 39.6k tokens at the median, leaving out the no-tools test (25.1k), against 37.2k. This measurement does not split the growth between `CLAUDE.md` and the harness.

> [!question] Guess
> The table caused the change in how sessions start. Nothing else aimed at it landed in between, but the work was different (more sessions were given a change by name), the sample is small, and the script and the original one do not match commands in exactly the same way. The larger share of sessions reading conventions and workflow probably comes from longer sessions that promote and archive changes.

**Outcome:** keep the table. The `knowledge/index.md` row is the one agents do not follow: they search instead, which works. No follow-up task.
