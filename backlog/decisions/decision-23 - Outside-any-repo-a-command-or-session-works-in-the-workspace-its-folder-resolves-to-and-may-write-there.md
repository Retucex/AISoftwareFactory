---
updated_date: '2026-12-22T20:35:39Z'
id: decision-23
title: >-
  Outside any repo, a command or session works in the workspace its folder
  resolves to, and may write there
date: '2026-12-22T20:30:44Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The owner wants to start anywhere and work on any registered repo, or on none (grilling, 2026-12-22). decision-5 made the default workspace only the place factory register suggests, never where work lands automatically, and matched a repo to its workspace by origin URL alone. So a session started in the folder that holds the repos got nothing, commands other than next failed there, and a repo with no origin was never recognised.

### Related

- decision-5: amended in these two points; its hooks, guard and machine list still hold
- decision-18: holds, workspaces are not merged
- knowledge/ideas/work-from-any-folder.md: the idea and its requirements
- knowledge/ideas/session-pointer.md: what sessions get in every other folder outside a repo
- change:work-from-any-folder: builds points 1 to 3
- knowledge/ideas/easier-registration.md: point 4
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1. A folder outside any git repo resolves to a workspace: when registered checkouts are below it, the default workspace if it registers one of them, else the first listed that does; with none below it, the default workspace. The home folder and the folders above it never count as holding checkouts.
2. A session started in a folder that holds registered checkouts loads that workspace in full. In any other folder outside a repo it gets a short pointer to the workspaces.
3. Commands that need a workspace use the resolved one there, writes included, and name it in their output.
4. A repo with no origin is matched by its recorded checkout path, worktrees included. Origin stays the match for every repo that has one.
5. In an unregistered repo nothing changes: hooks stay silent and no work lands anywhere.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Work can start from any folder. A write can land in the default workspace unasked, so the output must always say where it wrote. A session in a folder of repos pays for the full instructions; one in the home folder does not. A repo with no origin that is moved must be recorded again.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
The pointer everywhere outside a repo: the agent must fetch the rules itself in the folder most work starts from. The full workspace everywhere: every unrelated session in the home folder pays for it. Only folders directly holding a checkout: repos grouped in subfolders are missed. Refusing writes without --workspace: safer, but breaks working from anywhere.
<!-- SECTION:ALTERNATIVES:END -->

