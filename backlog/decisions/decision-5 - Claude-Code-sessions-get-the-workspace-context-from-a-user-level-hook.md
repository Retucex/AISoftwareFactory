---
updated_date: '2026-12-22T20:30:44Z'
id: decision-5
title: Claude Code sessions get the workspace context from a user-level hook
date: '2026-12-12T02:31:07Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
People start sessions in the product repo by habit. With the old approach (start in the workspace, --add-dir the product repo) the workspace CLAUDE.md never loaded there, and at footprint none skills wrote factory files into TeensyPilot. TASK-13 tried five leads hands-on: knowledge/research/session-start-folder.md.

### Related

- no change: built (TASK-8) before this repo used OpenSpec changes for its own work
- decision-23: amends this for folders outside a repo and repos with no origin
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
The Claude Code adapter (TASK-8) installs, once per machine and at user level:
- a SessionStart hook that maps the session's repo to its workspace by origin URL against the repo docs' resource key, and prints the workspace CLAUDE.md, the repo doc path and, at footprint none, the no-factory-files rule;
- permissions.additionalDirectories with each workspace, for read access;
- a PreToolUse guard on Write|Edit that refuses factory paths in repos registered at none.
Workspaces on a machine are listed in ~/.config/factory/workspaces, written by factory init (TASK-19). The first entry is the default workspace: only the place factory register suggests, never where work lands automatically. In a repo nobody has registered, the hook and guard do nothing and factory skills write nothing.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Sessions can start anywhere, footprint stays zero, and setup moves from every session to once per machine. Starting in the workspace keeps working. Costs: a user-level hook running one git call at every session start on the machine; the guard does not see Bash redirects, so it is a backstop. Other AI tools need their own adapter answer; the URL mapping and machine list carry over.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
--add-dir plus CLAUDE_CODE_ADDITIONAL_DIRECTORIES_CLAUDE_MD=1 (works, but a flag in every session; settings-based additionalDirectories does not load CLAUDE.md); an excluded CLAUDE.local.md importing the workspace (a file and an approval per repo); a factory wrapper command (does not fix the habit); a guard alone (stops the leak, gives no context).
<!-- SECTION:ALTERNATIVES:END -->

