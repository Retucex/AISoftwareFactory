---
type: research
title: What one small session loaded and did (TASK-143)
description: Context loaded at start, steps taken and result for a session that added one task, with the waste it showed.
status: stable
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
| Factory hook output | None appeared | No |

Most of what was loaded came from the harness and the user's connectors, not from this repo. Only `CLAUDE.md` is the factory's to shorten.

### Review afterwards: what the laptop lacked

The session ran on the owner's laptop. A later review on the desktop found:

- **No memories travel.** Claude Code keeps memory per machine and per project path. The desktop holds five memories for this repo, including rules the owner gave as feedback (create a phase's tasks before its work, update `docs/user-guide.md` with usage changes). None of them reached the laptop session. Rules that should hold in every session belong in files the repo carries; TASK-144 sorts the existing memories.
- **The hook explanation was wrong.** The session blamed the missing hook output on the checkout having no `.claude/` folder. `factory adapter claude-code` writes its hooks to the user's Claude Code settings, not the repo. And the session hook prints only in a product repo that some workspace's `knowledge/repos/` lists; this repo lists none, so no output is expected here even with the adapter installed. `CLAUDE.md` loads on its own.
- **The adapter may not have been run.** The desktop shows the pinned `mattpocock-skills:*` skills; the laptop session reported "no factory skill". Either the adapter is missing on the laptop or those skills were counted as general ones. `factory doctor` on the laptop would tell.

> [!question] Guess
> If the adapter was missing, this sample is of a half set-up machine, not a typical session.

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
- **A claim ahead of the evidence.** The task says the mode "changes a requirement of the view spec". The agent had only searched that spec, and the search showed no requirement for the two-pane layout or Enter. The mode more likely adds a requirement. The owner's question brought this out; the task text was corrected in the review afterwards.
- **Rule 9 needed explaining.** It says "changes a toolkit requirement" and does not say outright that new behaviour counts.
- **Rule 9 not followed.** Having judged that the work needs a change, the agent still pushed the task with no change label and no acceptance criteria, leaving only a note to promote it.

## Recommendation

> [!question] Guess
> These are the agent's suggestions from one session; the owner has not confirmed them.

1. In rule 9, say "adds or changes a toolkit requirement".
2. Use this as a first sample for TASK-141, and measure tokens there, split into harness, connectors and repo.
3. For sessions in this repo, try turning off connectors the work does not need; that may save more than trimming `CLAUDE.md`.
4. Add a line to `CLAUDE.md` about quoting wildcards only if the failure recurs in other sessions. It recurred once, in the desktop review session (`.claude/*` under zsh).
5. Move rules that live only in one machine's memory into the repo (TASK-144), and check the adapter is installed before taking a session as a sample.

## Session log

The owner's messages are verbatim. Agent replies are condensed, and commands are summarised with what they returned. Account details and the harness's own instructions are left out.

**Owner:** "add a task so add new view mode in factory view, where the right panel is gone and pressing enter on the item open the item in a "popup" that still takes most of the screen"

| Call | What it ran | What came back |
|---|---|---|
| 1 | `ls` changes and specs, `cat` TASK-142, `grep` for "factory view" in tasks, specs and docs, `grep` workflow for the fast lane | Four open changes, 12 specs, TASK-142's text, the fast-lane rule; the specs and docs search failed on a zsh wildcard |
| 2 (parallel with 1) | `ls` and `grep` for view code in `Factory.Cli` | Nothing: both failed on zsh wildcards |
| 3 | `grep` the view spec, find files using `ConsoleKey` or `Terminal.Gui`, `backlog task create --help`, last commit | Only text-pane lines for archived changes; six files, five of them in `Tui/`; the create options |
| 4 | `grep` `ViewApp.cs` for keys and layout, and `ViewCommand.cs` for keys | List at 45% width, links and text on the right; Enter goes to the links, Esc asks to quit |
| 5 | `backlog task create`, `git add`, recent task commit subjects | TASK-143 created |
| 6 | `git commit`, `git push` | `1ee0b8c` on `main` |

**Agent:** Reported TASK-143 as added and pushed, with what it covers, the guess about the popup's content and Esc, the need for an OpenSpec change first, and four open questions: how to switch modes, whether the choice is remembered, the default, and links inside the popup.

**Owner:** "did we need this to be a change?"

**Agent** (no calls): Yes, by rule 9, since a new view mode changes the command's behaviour and size does not matter. Corrected itself: the view spec does not seem to describe the two-pane layout or Enter, so this would probably add a requirement. No change exists yet. The owner can waive it; the agent would still do a small one, because the mode switch and the default need deciding.

**Owner:** "can you describe what was loaded in your context, what steps you took, and what the result was? Save that as a research item"

| Call | What it ran | What came back |
|---|---|---|
| 7 | Read TASK-141, the research template, a recent research doc and parts of the conventions; `wc -c CLAUDE.md`; looked for `.claude/` | The house format; 6,793 bytes; no `.claude/` folder; `factory index` has no `--help` |
| 8 | Wrote this doc, ran `factory index` | 22 docs valid, index rebuilt |
| 9 | `git commit`, `git push` | `909ac90` on `main` |

**Owner** (while call 9 was running): "also save our session in that document"

**Agent:** Added this log, checked it with `factory index`, then committed and pushed it.
