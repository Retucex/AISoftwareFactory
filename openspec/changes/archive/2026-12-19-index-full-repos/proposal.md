## Why

At footprint `full` a repo holds its own board and changes, and nothing checks them. Run in the workspace, `factory index` reads only the workspace's own board and stores and says they agree. Run in the repo, where the repo's tracker doc says to run it, it fails with "no factory.yml here or above". An idea in the workspace whose `change:` names a change in the repo is not checked either ([onboarding on TeensyPilot](../../../knowledge/research/onboarding-slice-teensypilot.md), findings 6, 10 and 11).

## What Changes

Decisions: none.

- **The workspace's index covers its repos at `full`.** For each one whose checkout this machine has recorded (by `factory register` or `factory map <path>`), index runs the checks of labels and changes, `openspec validate`, finished changes, acceptance criteria and task documentation on the repo's board and store. Each line names the repo.
- **A repo it cannot find is named as skipped.** A warning only, even with `--check`: a teammate without that checkout has nothing to fix.
- **`factory index` runs from a registered repo.** With no `factory.yml` here or above, it checks the workspace that registered the repo, as `factory tasks-md` finds its board, and counts the folder it runs in as that repo's checkout. The tracker doc's instruction then works as written, so the template stays as it is.
- **A doc's `change:` is checked** against the workspace's stores and the repos' own. It is reported like a label that names no change: a warning, a failure under `--check`. When the doc may mean a repo this machine lacks, index says nothing.

## Capabilities

### New Capabilities

### Modified Capabilities

- `index`: covers repos at `full`, runs from a registered repo, and checks a doc's `change:`.

## Impact

- Code: `groma:indexcommand`, `groma:linkcheck`, `groma:taskdocs`, and a new class that walks the repos.
- Docs: `docs/workflow.md` §4, `docs/user-guide.md`.
- Cost: for each repo at `full`, the same tool calls as for the workspace, side by side.
- Testing: end-to-end tests with stand-in tools: a good link, a broken link and a missing checkout.
- Out of scope: links between the repo's own decisions and changes, and `--review` candidates, at `full`; a repo at `specs`, whose tasks are on the workspace's board.
