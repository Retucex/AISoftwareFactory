## Why

The context a session gets follows the folder it starts in, not the work. Started in the folder that holds the repos, it gets no workspace rules and no notices, and `factory notices`, `links` and `index` fail there. Started in one repo, it never sees another repo's notices, and nothing says where a task's code is checked out. `factory next` now lists work across every registered repo, so starting that work is the next gap ([the idea](../../../knowledge/ideas/work-from-any-folder.md) and [the session pointer](../../../knowledge/ideas/session-pointer.md), settled with the owner on 2026-12-21 and 2026-12-22).

A fault found while writing this makes it urgent. Claude Code replaces a hook output over 10,000 characters with a file path and a preview of up to 2,000, and does not ask the model to read the file ([hooks reference](https://code.claude.com/docs/en/hooks), read 2026-12-22). With today's workspace template, `factory hook session-start` prints 10,208 characters in a registered repo (measured 2026-12-22), so those sessions already miss most of the rules.

## What Changes

Decisions: decision-23.

- **One lookup for folders outside a repo.** A folder with registered checkouts below it resolves to the workspace that registers them, any other folder to the default workspace. The home folder and those above it never count as holding checkouts. Only checkouts of listed workspaces that still exist count. `next`, `notices`, `links`, `index` and `view` all use it, writes included, and name the workspace.
- **Sessions in a folder of repos load the workspace:** its instructions and all its active notices.
- **Sessions in any other folder outside a repo get a pointer:** a few lines per workspace, with no instructions or notices, since most sessions there are about something else.
- **The repo list is a hook of its own,** `factory hook repos`, so it takes nothing from the instructions' room. It also names the other workspaces with repos below the folder. People run `factory adapter` again once after upgrading; doctor says when a hook is missing.
- **The instructions always arrive.** When the context would pass 10,000 characters, the hook prints the facts and an instruction to read the workspace's `CLAUDE.md` first, in place of its text. The template is also shortened, new rule included, until its output fits with room for a person's own rules.
- **`factory work <task>`** gives a task's context from any folder: repo, checkout, where its files are, the notices in force. It names the `CLAUDE.md` rather than printing it, so a switch of task stays cheap. It uses the checkout it runs in when that is the task's repo, as `next` does, else the recorded one.
- **`next` in a repo counts the ready tasks in other repos** and lists everything with `--all`.
- **`links` runs in a registered repo,** on the workspace that registers it, as `notices` does. It still reads no repo's own board or `openspec/`: in a repo at `full` it refuses a task or decision ID instead of showing the workspace's item with the same ID.
- **Docs and skill.** The workspace `CLAUDE.md` template and the `/factory` skill tell agents to run `factory work` before a task.

## Capabilities

### New Capabilities

- `workspace-lookup`: which workspace a command or session uses in a folder outside any repo.
- `work`: a task's context, from any folder.

### Modified Capabilities

- `hook`: what a session outside a repo gets, the repo list, and staying within the output limit.
- `notices`: sessions in a folder of repos load them.
- `next`: the lookup outside a repo; the count of other repos' work and `--all` inside one.
- `links`: runs in a registered repo.
- `copilot-adapter`: writes the repo list hook too.
- `doctor`: reports a missing hook.

## Impact

- Code: `groma:hookcommand`, `groma:noticescommand`, `groma:nextcommand`, `groma:linkscommand`, `groma:indexcommand`, `groma:viewcommand`, `groma:repos`, `groma:workspace`, `groma:machine`, `groma:adaptercommand`, `groma:copilotadapter`, `groma:doctorcommand`, and a new command for `factory work`.
- Docs: `docs/user-guide.md` §4 and §6, `docs/distribution.md` §5 (including its line that work never lands in the default workspace), `docs/conventions.md` §5.2 (the files `factory work` reads, and those `next` now reads in a repo), both adapters' READMEs, `skills/factory/SKILL.md` and `templates/workspace/CLAUDE.md`.
- Compatibility: sessions in a repo or a workspace get what they got, but for a context over the limit. Existing workspaces take the shorter template through `factory refresh`.
- Speed: the hooks run at every session start on the machine, also outside repos, so they read only the machine's lists and the repo docs. In a repo, `next` now reads the boards of the other repos at `full`. `next` is already at the speed check's margin, which TASK-188 settles first.
- Testing: end to end through the commands, as `NextTests` does, with real git checkouts and a home folder set for the test. One test renders the shipped template and checks the hook's output fits the limit.
- Out of scope: the label `global` and unassigned tasks ([global-work](../../../knowledge/ideas/global-work.md)); the repo switch in the view ([view-repo-switch](../../../knowledge/ideas/view-repo-switch.md)); repos with no `origin`, `--all` and `--no-map` on register ([easier-registration](../../../knowledge/ideas/easier-registration.md)), so point 4 of decision-23 is built there; `view` run inside a registered repo, which `view-repo-switch` adds; `links` reading the repos' own boards and stores; loading a repo's context unasked when a session moves into it; merging workspaces.
