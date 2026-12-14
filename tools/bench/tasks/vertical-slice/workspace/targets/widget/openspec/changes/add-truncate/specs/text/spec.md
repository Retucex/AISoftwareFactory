## ADDED Requirements

### Requirement: Truncate keeps short text

`truncate(text, max)` SHALL return `text` unchanged when it has at most `max` characters.

#### Scenario: Short title

- **WHEN** `truncate("Groceries", 20)` is called
- **THEN** it returns `"Groceries"`

### Requirement: Truncate cuts at a word boundary

When `text` is longer than `max`, `truncate` SHALL cut it at the last space that leaves room for one `…` character, drop trailing spaces, and append `…`, so the result has at most `max` characters.

#### Scenario: Long title

- **WHEN** `truncate("Plan the spring garden beds", 16)` is called
- **THEN** it returns `"Plan the spring…"`

#### Scenario: One long word

- **WHEN** `truncate("Supercalifragilistic", 8)` is called
- **THEN** it returns `"Superca…"`

### Requirement: Truncate rejects a width below one

`truncate` SHALL throw a `RangeError` when `max` is less than 1.

#### Scenario: Zero width

- **WHEN** `truncate("x", 0)` is called
- **THEN** it throws a `RangeError`
