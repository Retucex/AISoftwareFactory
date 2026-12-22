## Why

`factory index --review` lists each decision and change whose texts are alike and that do not name each other, to catch a missing link. It repeats a question already answered: a proposal's `Decisions:` line says which decisions the change builds, or `none`. On 2026-12-21 this check gave 7 of review's 18 candidates, and in all 7 the proposal's line had left the decision out. People and agents read those pairs at each review and change nothing ([the review of decisions](../../../knowledge/research/role-of-decisions.md), agreed by the owner on 2026-12-21).

## What Changes

Decisions: none.

- **Review no longer compares texts.** The `possibly-related` kind goes from the text output and from `--json`, with its scoring code and tests.
- **The `Decisions:` line stays required.** It is what makes the check redundant, so review still lists a proposal without one, and an accepted decision that no change builds.

## Capabilities

### New Capabilities

### Modified Capabilities

- `index`: review stops listing possibly related decisions and changes.

## Impact

- Code: `groma:linkreview` (the pair scoring) and its tests.
- Docs: the list of review candidates in `docs/user-guide.md`.
- Testing: the existing end-to-end review tests, with one on a similar, unlinked pair that review no longer lists.
- Accepted cost: an author who wrongly writes `none` is caught only when no other change names that decision.
- Out of scope: the other review checks; where a choice is recorded (workflow §6), a docs task of its own.
