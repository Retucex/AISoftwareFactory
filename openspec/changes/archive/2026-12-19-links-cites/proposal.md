## Why

`factory links <path>` on a research doc says "No linked items" even when the doc names tasks and other docs in its `sources:` ([session-load audit](../../../knowledge/research/session-load-audit.md)). Links come only from Related lists, labels and body mentions, so a research doc is a dead end for an agent that starts from it. `factory index` already treats a task or decision that names a doc as citing it, so the two commands disagree on what "cites" means.

## What Changes

Decisions: none.

- **Cites.** A `sources:` entry whose `resource` resolves to a workspace item (a task, decision, change, spec or `knowledge/` path) is a one-way **cites** link from the doc to that item. URLs and files outside the workspace stay plain provenance.
- **links and view** show cites in both directions: on the doc ("cites") and on the cited item ("cited by").
- **index** uses the same definition for its uncited-docs review. Its research status warnings do not change: they follow the decisions and tasks that rely on a note, and those have no `sources:`. A cites link has no reverse to check, so no reciprocity warning.
- **Conventions §5** gets one paragraph defining cites.

## Capabilities

### New Capabilities

### Modified Capabilities

- `links`: shows cites links from a doc's sources.
- `view`: shows the same cites links, through the shared join.
- `index`: counts sources as citations.

## Impact

- Code: the shared link join in `Factory.Cli`, its JSON output (a new link kind), index's citation reader.
- Docs: `docs/conventions.md` §5.
- Testing: unit tests for resolving sources; an end-to-end test of `factory links` on a doc with task and URL sources.
- Out of scope: writing sources from other item kinds; two-way checks.
