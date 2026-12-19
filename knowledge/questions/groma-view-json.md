---
type: question
title: "groma: JSON output for view"
description: "Draft issue for groma: view --json, so other tools can read a map without parsing text."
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

A draft issue for https://github.com/MrLesk/groma.md, not sent. Once it is, put its URL in `resource` and on TASK-58.

**Title:** `groma view --json`

**Body:**

groma 0.8.0.

**What I want to do.** Read a map from another tool: whether an element exists, its children, its relationships, and which source files it owns.

**What happens.** `groma view [target] --plain` prints text meant for people and agents. There is no structured form, so a tool has to parse headings and columns that may change between releases.

**What would help.** `groma view --json` and `groma view <id> --json`, with the data `--plain` shows: id, type, title, parent, children, relationships and source files, and a version number for the shape. An exit code or an empty result that tells "no such element" from "no map here" would help too.

**What I do today.** I parse `groma view <id> --plain`, one call per element.

## Context

It would retire the text parsing in `factory links`, `factory index` and the work view ([research](../research/unified-work-view.md) §3). Optional: nothing waits on it.

## Answer
