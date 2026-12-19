## Why

The top bar of `factory view` leaves out a numbered list whose type has no docs, and shows it only while it is open. In a workspace with no questions the bar goes from `5 ideas` to `7 research`, and `6 questions` appears only after a person presses `6`. The owner reported it as a bug on 2026-12-19.

## What Changes

Decisions: none.

- **Numbered lists are always in the top bar.** All nine show, with or without docs, so each number key's list can be read. `t` and `T` step through the top bar's lists, so they now stop at empty numbered lists too.
- **Lists without a number** (repos, systems, interfaces, unknown types) still show only when they have docs.

> [!question] Guess
> The owner named only questions. The same rule is applied to ideas, research, retrospectives and notices.

## Capabilities

### New Capabilities

### Modified Capabilities

- `view`: the top bar names every numbered list, whether or not it has docs.

## Impact

- Code: `groma:viewmodel`.
- Docs: `docs/user-guide.md` (The work view).
- Testing: unit tests on the view model, and one on the screen.
- Out of scope: the number keys and their order.
