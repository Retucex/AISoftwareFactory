---
name: factory-footprint
description: Move a registered repo to footprint none, specs or full, once its team agrees.
argument-hint: "<repo> <none|specs|full>"
disable-model-invocation: true
---

# Factory Footprint

Get the team's agreement, then have `factory footprint` move the repo's factory files. The command makes every edit and leaves it uncommitted, in the workspace and on a new branch of the repo; its output names the next steps. This skill settles what the command cannot know, and relays what it says.

Work in the factory workspace: the folder with `factory.yml`, or the one the session's start context names.

## 1. Look before asking

- The repo and the footprint wanted: the arguments, or the registered repo the session is in. The repo doc `knowledge/repos/<repo>.md` has its present `footprint`, its `tracker` and its *Owner and contacts*. A repo no workspace registers: name `/factory-register <path>` and stop.
- Whether a move is under way: `.factory/moves/<repo>` in the workspace. With one, go to step 4.
- Who works in the repo: `git -C <checkout> shortlog -sn --since="1 year ago" HEAD`, beside the contacts. The checkout is on the repo's line in `${XDG_CONFIG_HOME:-~/.config}/factory/checkouts` (workspace, repo, path).

A repo with a `tracker` cannot go to `full`, where its own board would own the status: offer `specs`, which keeps the tracker.

## 2. Get the agreement

Ask these together, with what you found:

1. **Who else works in the repo**, and has someone who can speak for them agreed to this move? Say what it means for them:
   - Up, from `none`: the specs, glossary, skills' config and map come into their repo, through a pull request.
   - Down, to `none`: those files leave the repo, and a team that uses them loses them there.
   - To or from `full`: the board enters or leaves the repo. Open tasks and all decisions are made again on the other board with new numbers; finished tasks stay behind.
2. **The map**, for a move to `none`: it moves to the workspace and the repo's folder gets a `.groma` link git does not show. Only a person who wants nothing at all in the folder takes `--no-map`, which gives the map up.

The answer you need is a clear yes to this move: from someone who can speak for the others, or from the person when nobody else works there. "They won't mind", or silence about people the history shows, is no yes. Without it, run nothing: say whose agreement is missing, and offer a short message the person can send them.

## 3. Run the move

```sh
factory footprint --workspace <workspace> [--no-map] <repo> <none|specs|full>
```

**When it refuses,** nothing has changed. Give the person its reason and the fix it names, and run it again once they have dealt with it. The fix is theirs to choose where it touches their work: uncommitted changes, a task in progress, files in the way.

**When it stops to ask,** the question is the person's. The command asks only in a terminal, and your shell is none, so it stops instead:

- *Edited skills' config:* list the files it names, whose edits the move would lose. The person runs the same command in their own terminal, where it shows the edits and asks.
- *Copies changed since the move was prepared* (step 4): show the differences it printed. They have to be on the repo's default branch first. Pass `--yes` only when the person says that they are, or that they can go.

**When it says it stopped half way,** show what it printed and `git status` of both places, and let the person decide.

When it has run, tell the person, from its output:

- the branch to review and the steps the output lists, commands included. Into the repo, the workspace stays in charge until the last step, the same move again after the merge: `/factory-footprint <repo> <footprint>`;
- old and new numbers, when tasks or decisions moved;
- every warning, with what is left to a person: a label the new board does not list (added by hand to `labels:` in the branch's `backlog/config.yml`, before the branch is committed), mentions of old numbers to check, tasks that stay on the old board, links lost between boards.

Commits, pushes and pull requests are the person's. Do one only when they ask for it, with the commands the output gives.

You are done when the person has the branch, the steps and every warning.

## 4. A move under way

`.factory/moves/<repo>` means that the first run of a move into the repo was done, and the repo is still at its old footprint. Its `to` and `branch` say which move and where. Ask which the person wants:

- **Finish**, once the branch is merged into the default branch: confirm that the team's yes still stands, then run step 3's command with the same footprint, and report as there. It checks the merge itself, sets the footprint and removes the workspace's copies. Before the merge it refuses and names the files that are missing.
- **Give it up:** run it with the footprint the repo has now. It drops the record and names the branch, for the person to delete, with its pull request; a branch already merged has to be reverted.

A move to another footprint than the one prepared starts with one of these two.
