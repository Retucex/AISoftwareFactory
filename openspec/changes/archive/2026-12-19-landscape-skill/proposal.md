## Why

[workflow.md](../../../docs/workflow.md) §9 documents `/factory-landscape`, and no spec or skill builds it. A team or org workspace has an `architecture/` folder that nothing fills, so nobody can ask which of its systems use which. The groma maps of the registered repos already hold the answer, one repo at a time: groma has no view over several repos. The research is [org-architecture.md](../../../knowledge/research/org-architecture.md).

## What Changes

Decisions: none.

- **A user-only skill, `/factory-landscape`**, reads each registered repo's map with `groma view` and writes one `system` doc per system in `architecture/`. No new command: groma reads, the skill writes, `factory index` checks and lists the docs in `knowledge/index.md`.
- **One generated block per doc.** The skill owns the text between two marker comments, whose first names the groma element the doc is for. Everything outside it belongs to the person. `title` and `description` follow the map until a person edits them.
- **Relationships come from the maps only.** An external system in one map links to another registered system when their names are equal. A near match is written as a guess, and a match a person settles in the doc's own text is kept.
- **Repos that cannot be read are named and skipped.** Their docs, and what their maps said last time, stay.

This differs from the research in two places. It planned a script; a skill comes first, since matching names and reporting gaps need judgement, and a freeform step that keeps repeating becomes a command later (decision-17). It planned an `architecture/index.md`; `knowledge/index.md` already lists `system` docs, so a second index would repeat it.

> [!question] Guess
> A skill gives a stable enough result for real landscapes. It was walked by hand on a small fixture; a workspace with many repos may need the script.

## Capabilities

### New Capabilities

- `landscape`: the team and org view in `architecture/`, rebuilt from the registered repos' groma maps.

### Modified Capabilities

None.

## Impact

- Skill: `skills/factory-landscape/`, and a line in the front door, `skills/factory/SKILL.md`. No CLI code.
- Docs: `docs/workflow.md` §8, `docs/conventions.md` §4 (the `system` doc's body), `docs/user-guide.md`, `README.md`.
- Testing: `claude plugin validate skills`, and the skill's steps followed twice on a throwaway workspace with real groma maps.
- Out of scope: writing `interface` docs (the skill names the relationships that have none), reading other team workspaces' `architecture/` from an org workspace, relationships groma does not see (pipelines, docs repos: [cross-repo-relationships.md](../../../knowledge/ideas/cross-repo-relationships.md)), and running on a schedule.
