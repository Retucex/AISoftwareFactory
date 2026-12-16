## Why

Change `decision-change-links` makes `factory index` enforce the links it can check for certain: both sides of a decision–change link, and Related entries that name nothing. The commonest gap is one neither side records: a decision that a change builds but neither mentions, a decision task closed with no decision recorded, a task that changed a requirement without a change, or a guess that is settled but still marked. Spotting these takes judgement, so they cannot be failures. They are still cheap to list as candidates for an agent or a person to check now and then.

## What Changes

Decisions: none.

- **`factory index --review`** runs the usual checks and then lists **candidates**: items that may be missing a link or be out of date. Candidates never change the exit code, and `--check` never lists them. With `--json`, index prints the candidates as JSON for an agent to work through: each one has a kind, the items involved, the reason it was flagged, and the commands to look closer (`factory links <item>`).
- **Candidates**, cheapest first:
  1. an accepted decision whose Related list names no `change:` and has no `no change:` entry;
  2. a Done task labelled `decision` that no decision's Related list names;
  3. a change whose proposal has no `Decisions:` line;
  4. a `> [!question] Guess` callout that names a task now Done;
  5. a knowledge doc that no task, decision, change or other knowledge doc cites;
  6. a Done task with no change label whose commits touch a capability's code (a fast-lane test after the fact);
  7. a decision and a change with no link between them whose texts overlap strongly, ranked by score.
- **Recording "no link".** A decision that no change builds says so in its Related list with a `- no change: <why>` bullet, and candidate 1 skips it. Candidates 4 to 7 have no dismissal: they appear only when someone asks for a review, and resolving them means adding the link, settling the guess, or leaving it.
- **Instructions.** The workspace `CLAUDE.md` template says what to do when asked to review links: run `factory index --review --json`, read both sides of each candidate, then add the link, record `no change:`, settle the guess, or leave it and say why.

> [!question] Guess
> Candidate 6 needs to know which code belongs to which capability. Nothing records that yet: the choice (a path list in each living spec's Purpose, a map in `factory.yml`, or groma elements) is the first step of its slice.

> [!question] Guess
> Candidate 7's score (shared rare terms in titles and bodies, and creation dates close together) is a first idea. Its slice tunes it on this repo's decisions and changes before it ships.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `index`: a `--review` mode that lists candidates, with `--json`.
- `init`: the workspace instructions say how to work through a review.

## Impact

- Code: `IndexCommand.cs` (the flag and output), a new review module beside `LinkCheck.cs` with one pure function per candidate (rows in, candidates out), reusing the Related list reader and change `decision-change-links`'s `Decisions:` line reader. Candidate 6 reads `git log` for `TASK-<n>` commits.
- Templates and docs: `templates/workspace/CLAUDE.md`, the toolkit `CLAUDE.md`, conventions.md §5.1 (`no change:`), user-guide.md (`--review`). Existing workspaces get the template text through `factory refresh`.
- Testing: unit tests per candidate on fixture rows; an end-to-end `factory index --review --json` test on a fixture workspace, checking that `--check` still passes when there are candidates. Candidate 7 is also run on this repo and its top results read by hand before it ships.
- Depends on change `decision-change-links` (the `Decisions:` line).
- Out of scope: a dedicated review skill (the toolkit has no `skills/` yet; the instructions do the job until it does), and running review from `factory next` or a hook.
