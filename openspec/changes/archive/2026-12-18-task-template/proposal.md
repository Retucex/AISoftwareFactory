## Why

Ideas, questions, research and repo docs each have a template; tasks do not. What a good task holds is described only for slices, in `/factory-slice` step 5. Fast-lane tasks, review findings turned into tasks and tasks a person asks for in passing have only the tracker doc's bare create command, so what they hold depends on the session that wrote them. On 2026-12-17, 11 open tasks on this board had no acceptance criteria. Every task should have a solid description and good criteria, whoever writes it ([TASK-152](../../../../backlog/tasks/task-152%20-%20Task-template-one-shape-for-the-tasks-agents-and-people-write.md)).

## What Changes

Decisions: none.

- **`templates/task.md`.** A short guide to the fields of `backlog task create`, with one example command for a fast-lane task and one for a slice. It is not a file to copy: Backlog.md writes the task file, and the factory never edits task files by hand.
- **What it says:** the title names what works once the task is done; the description gives the need and what the reader cannot look up, not a plan or a restatement of the criteria; each criterion is one line a reviewer can check, tests and docs included; and when to set labels, docs, references, dependencies and priority.
- **Good and bad examples.** The template shows a thin description and a vague criterion, each beside a solid one, since those two fields are what it is for.
- **Two kinds of task.** A slice carries its change's label and links its delta specs with `--doc`. A fast-lane task says in its description that it changes no requirement. A small task needs only a title, a description, one criterion and the labels its board requires.
- **It agrees with Backlog.md.** `backlog instructions task-creation` already gives general advice on writing tasks. The template is short enough to use alone, adds what is particular to the factory, and names that guide for the rest (scope, subtasks, shell quoting).
- **One source.** `/factory-slice` step 5 points to the template for the fields, and keeps only what belongs to slicing (publishing order, finishing). The tracker doc keeps its create command, because at footprint `full` it lives in a repo whose team may not have the toolkit, and points to the template for what to write. The workspace `CLAUDE.md` template, which every session loads, states the minimum in its rule on tasks (a description that gives the need, and at least one criterion a reviewer can check) and points to the template; `factory refresh` brings that to existing workspaces. This repo's own `CLAUDE.md` gets the same line.
- **A check.** `factory index` warns about each open task with no acceptance criteria. It reads the count from `backlog task list --json`. It cannot judge whether a criterion is good; the template and the instructions carry that. It is a warning even under `--check`, so boards with older tasks do not start failing CI. Tasks whose shape the tracker doc's wayfinding section sets, and tasks not yet triaged, are skipped.
- **Docs.** `docs/conventions.md` §4 says tasks have a template, and which tool writes the file.

## Capabilities

### New Capabilities

- `task-template`: the shape of a task, for slices and fast-lane tasks, and the one place it is stated.

### Modified Capabilities

- `index`: it warns about open tasks with no acceptance criteria.
- `init`: the workspace `CLAUDE.md` it writes states the minimum for a task and points to the task template.
- `register`: the Backlog.md tracker doc it writes points to the task template.

## Impact

- Code: `groma:indexcommand`, `groma:linkcheck`, for the check.
- Templates, docs and a skill: `templates/task.md` (new), `templates/workspace/CLAUDE.md`, `templates/agents/issue-tracker-backlog.md`, `skills/factory-slice/SKILL.md`, `docs/conventions.md`, this repo's `CLAUDE.md`. The skill and templates are agent-facing text, so they follow conventions §7.
- Testing: the init and register end-to-end tests check that the rendered `CLAUDE.md` and tracker doc name the template. The template's example commands are run on a scratch board. An index end-to-end test covers the warning on a fixture board.
- `rules-not-in-memory`, `start-points-template` and `map-work-source` also change the workspace `CLAUDE.md` template, in other places. No order between them is needed.
- Out of scope: judging the quality of a description or criterion in code; a check for an empty description (`backlog task list --json` does not give it, and no open task has one today); adding criteria to existing tasks; templates for maps and decision tasks, whose shape is in the tracker doc's wayfinding section; tasks in a team's own issue tracker.
