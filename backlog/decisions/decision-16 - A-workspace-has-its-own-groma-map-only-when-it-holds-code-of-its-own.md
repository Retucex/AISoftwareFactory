---
id: decision-16
title: A workspace has its own groma map only when it holds code of its own
date: '2026-12-17T00:10:41Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
groma maps a codebase. A workspace usually holds knowledge, backlog and specs, and its products' code lives in registered repos, each with its own map (change:groma-maps). conventions §5.1 already names groma:<element-id> for a map at a workspace's root, but no command sets one up, because register and factory map act on registered repos and a workspace never registers itself. Some workspaces do hold code: this toolkit is its own workspace and holds the factory CLI in tools/factory/.

### Related

- change:groma-maps: builds this decision
- TASK-111: the task that asked for it
- TASK-113: factory map sets up and refreshes the workspace's map
- decision-15: the automaticUpdates write applies to this map too
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
factory map run with the workspace's root as its path (factory map . at the root) sets up the workspace's own map in groma/ at the root, with the same pinned scanners, automaticUpdates write and first scan as a repo's map. It sets the map up only when groma scanner discover recommends at least one scanner; otherwise it says the workspace has no code groma can scan and writes nothing. factory map with no repo also rescans the workspace's map when it has one. The AGENTS.md block groma init writes is removed (restored when tracked), because the workspace's CLAUDE.md already tells agents how to use maps. groma:<element-id> stays in conventions §5.1 for elements of this map.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- The toolkit gets a map of the factory CLI, and its tasks can name elements like groma:<element-id>.
- A workspace with no code (personal-factory) gets no map and no warning; g in factory view keeps saying the workspace has no map of its own.
- Index warns about an off-pin scanner in a workspace's map only when the map exists; a workspace without one is not a gap.
- The map is committed in the workspace like its other content; groma's .groma-state/ stays ignored.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Every workspace gets a map at init: an empty map in each workspace with no code, and a warning nobody can fix.
- No workspace map; remove groma:<element-id> from §5.1: the toolkit's own code, the one case today, stays unmapped.
- A setting in the workspace (a map: key) to opt in: one more key to keep, when scanner discovery already tells whether there is code.
<!-- SECTION:ALTERNATIVES:END -->

