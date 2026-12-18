## Why

The `factory-skills` spec names every factory skill `factory-<verb>`. The front door that decision-17 and [distribution.md](../../../../docs/distribution.md) §6 plan is `/factory`, with no verb, so building it (TASK-53) would break the spec as written.

## What Changes

Decisions: none.

- **One named exception.** The skills folder may hold one skill without a verb: `factory/SKILL.md`, the front door. Every other factory skill stays `factory-<verb>`.
- **The front door** says where the person is and names the next command to type. It changes nothing and is user-only, like upstream's router.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `factory-skills`: the skills folder allows the front door's name, and the front door's behaviour is required.

## Impact

- Skill: `skills/factory/`. No code: install and the adapters take the folder whole.
- Docs: `skills/README.md`, `docs/workflow.md` §9, `docs/distribution.md` §6, `docs/user-guide.md`.
- Testing: `claude plugin validate skills`, and a smoke run in this workspace.
- Out of scope: the other factory skills, which the spec already allows.
