---
type: question
title: "Backlog.md: references or labels on decisions"
description: "Draft issue for Backlog.md: let a decision carry references or labels, as a task does."
status: open
stage: operate
priority: low
tags: [upstream]
repos: []
tasks: [TASK-58]
resource:
answer:
---

## Question

A draft issue for https://github.com/MrLesk/Backlog.md, not sent. Once it is, put its URL in `resource` and on TASK-58.

**Title:** References (or labels) on decisions

**Body:**

backlog.md 1.57.4.

**What I want to do.** Link a decision to the tasks, docs and specs it affects, so a tool can follow the link from either side.

**What happens.** A task has `--ref`, `--doc` and `--label`. `backlog decision create` and `backlog decision edit` have none of them; they set only the title, status, replacement and the four text sections. `backlog decision list --json` therefore has nothing to join on.

**What would help.** `--ref`, `--add-ref` and `--remove-ref` on `decision create` and `decision edit`, as on tasks, kept in the frontmatter and included in `decision list --json` and `decision view --json`. Labels would also work.

**What I do today.** I keep a "Related" list as bullets at the end of the Context section and parse it. Changing one entry means passing the whole Context again.

## Context

It would retire the parsed Related list ([conventions](../../docs/conventions.md) §5.1) and the reads of decision files ([conventions](../../docs/conventions.md) §5.2). Optional: nothing waits on it.

## Answer
