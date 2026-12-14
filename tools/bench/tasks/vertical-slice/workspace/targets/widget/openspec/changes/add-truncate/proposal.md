## Why

Note titles overflow the sidebar. The app needs a helper that shortens a title to a width without cutting a word in half.

## What Changes

- Add `truncate(text, max)` to `src/text.js`: text of at most `max` characters is returned as is; longer text is cut at the last space that leaves room for an ellipsis (`…`), so the result is at most `max` characters; a single word longer than that is cut hard.
- Export it from `src/index.js` (a separate slice).

## Capabilities

### New Capabilities

- `text`: text helpers for note titles (truncation).

## Impact

- `src/text.js`, `src/index.js` and their tests in the widget repo.
- Testing seam: `node --test` on the pure function; no UI tests.
- Out of scope: measuring rendered width in pixels.
