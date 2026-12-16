---
updated_date: '2026-12-16T19:42:17Z'
id: decision-11
title: >-
  The work view is a Terminal.Gui TUI over a read-only factory join, not a local
  web page
date: '2026-12-14T20:24:35Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-55 looked at one view over Backlog.md tasks and decisions, OpenSpec specs and changes, groma maps and team trackers (knowledge/research/unified-work-view.md). Each tool has its own view; none joins them. The owner wants the view early so it gets tested on real work.

### Related

- no change: built (factory view) before this repo used OpenSpec changes for its own work
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Build a TUI on Terminal.Gui (C#, the factory CLI's language per decision-6). It is a front end over a read-only join, factory links, which reads through each tool's JSON commands. Every update the TUI offers runs the owning tool's command; it never edits their files. No tracker writes until a bridge contract v2 is decided.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Terminal.Gui (pinned at exactly 2.6.0 in Factory.Cli.csproj) is compiled into the factory binary as a ported command; the TASK-57 spike found it trim-clean under native AOT, at about +8 MB and +4 ms start-up. Agents use factory links --json directly. Nobody needs a browser or a local server.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
A local web page (factory serve): needs a server, a front end and auth because it runs commands; Backlog.md's own browser warns of the same hazard. Extending backlog browser: no plugin API, so a fork or an upstream feature. Obsidian Bases: read-only use only, and cannot show OpenSpec or trackers.
<!-- SECTION:ALTERNATIVES:END -->

