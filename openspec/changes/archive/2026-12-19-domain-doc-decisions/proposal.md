## Why

The `domain.md` that register writes into a repo at `specs` or `full` says decision records are "wherever the team keeps them (for example `docs/adr/`)". At `full` they are Backlog.md decisions on the repo's own board, and at `specs` they are on the workspace's ([conventions](../../../docs/conventions.md) §3). Nothing else in the repo corrects it ([onboarding on TeensyPilot](../../../knowledge/research/onboarding-slice-teensypilot.md), finding 4).

## What Changes

Decisions: none.

- **One template per footprint.** `templates/agents/domain-repo.md` is replaced by `domain-specs.md` and `domain-full.md`, beside `domain-none.md`.
- **At `full`** the doc reads decisions with `backlog decision list --plain` in the repo and records new ones on that board. It names no `docs/adr/`.
- **At `specs`** it reads and records them on the board of the workspace that registers the repo, titled `<repo>: ...`. The workspace's path is left out: the doc is committed to a shared repo, and paths differ per machine.
- **Both also say** that a decision about shared code goes through the team's own channel, as the `none` doc does.

## Capabilities

### New Capabilities

### Modified Capabilities

- `register`: the domain doc says where decisions are read and recorded.

## Impact

- Code: `groma:registercommand` picks the template.
- Testing: end-to-end register tests at `specs` and `full`.
- Out of scope: repos registered earlier keep their `domain.md`, which is the team's file; `factory refresh` does not touch a product repo.
