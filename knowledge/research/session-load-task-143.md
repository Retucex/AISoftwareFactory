---
type: research
title: What one small session loaded and did (TASK-143)
description: Context loaded at start, steps taken and result for a session that added one task, with the waste it showed.
status: draft
stage: research
tags: [workflow, context, tokens, retrospective]
repos: []
stale_after: 2027-03-17
sources:
  - title: TASK-143, the task the session created
    resource: ../../backlog/tasks/task-143%20-%20factory-view-list-only-view-mode-Enter-opens-the-item-in-a-popup.md
  - title: TASK-141, the wider session-load audit
    resource: ../../backlog/tasks/task-141%20-%20Audit-what-a-fresh-session-loads-and-how-agents-navigate-the-docs.md
---

## Question

In a session on 2026-12-17, just after `/clear`, the owner asked for one task: a list-only view mode in `factory view`. What was in the agent's context, what did it do, and what came out? This is one data point for TASK-141, not the whole audit.

> [!note] Method
> This is the agent's own account, written in the same session. Only the size of `CLAUDE.md` was measured; there are no token counts. The harness below is Claude Code; another harness loads other things.

## Findings

### Loaded before the first step

| Source | What it held | Used for this task? |
|---|---|---|
| Harness instructions | Tool use, permissions, safety, memory rules, commit attribution | Partly |
| Tool definitions | Full schemas for file, shell, agent and artifact tools; about 100 more tools by name only (mail, docs, artifacts, scheduling) | Only the shell tool |
| Connector instructions | Long guidance for artifacts and docs, short notes for others | No |
| Skill list | Descriptions of about 35 general skills (documents, widgets, charts, review); no factory skill among them | No |
| Agent types | Seven descriptions | No |
| Project `CLAUDE.md` | 6,793 bytes: rules, conventions, CLI notes | Yes: rules 3, 4, 9 and 10, and the `factory env` prefix |
| Git snapshot | Branch, clean status, last five commits | Yes: the top commit showed how tasks were last added |
| Memory | Instructions for the folder; no saved memories appeared | No |
| Factory hook output | None appeared; the checkout has no `.claude/` folder | No |

Most of what was loaded came from the harness and the user's connectors, not from this repo. Only `CLAUDE.md` is the factory's to shorten.

### Steps

Six shell calls in five rounds:

1. Listed changes and specs, read TASK-142 as a model, and searched `docs/workflow.md` for the fast-lane test. In parallel, searched for the view code; that failed.
2. Searched the view spec for pane and key words, found the `Tui/` files, read `backlog task create --help`, and looked at the last commit.
3. Searched `ViewApp.cs` for its layout and key handling.
4. Created the task with its description, a marked guess and the open questions, then staged it.
5. Committed and pushed to `main` (rule 10).

Afterwards the owner asked whether this needed to be a change. The agent answered from context, with no further calls.

### Result

- TASK-143 is on the board: To Do, medium priority, with a note to promote it to a change first. It has no acceptance criteria. Commit `1ee0b8c` is pushed.
- No OpenSpec change was created and no code was touched.

### What went wrong or was wasted

- **Shell differences.** Unquoted `--include=*.md` and a wildcard path failed under zsh, which cost the whole code search in step 1.
- **No map used.** The agent searched for the view code instead of reading `groma view --plain` first, as `CLAUDE.md` asks, and put no `groma:` reference on the task.
- **A claim ahead of the evidence.** The task says the mode "changes a requirement of the view spec". The agent had only searched that spec, and the search showed no requirement for the two-pane layout or Enter. The mode more likely adds a requirement. The owner's question brought this out; the task text still has the old wording.
- **Rule 9 needed explaining.** It says "changes a toolkit requirement" and does not say outright that new behaviour counts.

## Recommendation

> [!question] Guess
> These are the agent's suggestions from one session; the owner has not confirmed them.

1. In rule 9, say "adds or changes a toolkit requirement".
2. Use this as a first sample for TASK-141, and measure tokens there, split into harness, connectors and repo.
3. For sessions in this repo, try turning off connectors the work does not need; that may save more than trimming `CLAUDE.md`.
4. Add a line to `CLAUDE.md` about quoting wildcards only if the failure recurs in other sessions.
