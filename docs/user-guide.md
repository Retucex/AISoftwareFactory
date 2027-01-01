---
type: guide
title: User guide
description: How to use the factory, step by step: install, set up a workspace, register a repo, start a session, run a flow.
status: draft
tags: [guide, install, workspace, sessions]
---

# User guide

This guide is for people who use the factory on their own products. It says what to do, in order, and marks what works today and what is planned. For the reasons behind each choice, follow the links. Terms (workspace, product repo, footprint, adapter) are in [GLOSSARY.md](../GLOSSARY.md).

> [!note] Early days
> The toolkit is at 0.7.0. Several steps are still done by hand; each one names the task that will script it. The examples use Claude Code; GitHub Copilot CLI works too, and the places it differs say so.

## The idea in one minute

- The **toolkit** (this repo) holds the factory's tools, skills and docs. You install it once per machine.
- A **workspace** is your own git repo for ideas, research, specs and tasks. A personal workspace is enough to start.
- Your **product repos** hold code. You register each one in a workspace, with a **footprint** that says how much of the factory its team lets in. At footprint `none`, nothing is added to the product repo: its specs and tasks stay in your workspace, and teammates see only normal branches and PRs.

## 1. Install the toolkit

Once per machine. You need Node 22.20 or newer, npm and git. Clone the toolkit at a release tag and run the bootstrap: it downloads the factory binary for your machine, checks its sha256 against the lockfile, and installs the pinned tools.

```sh
git clone --depth 1 --branch v0.7.0 https://github.com/Retucex/AISoftwareFactory factory-toolkit
sh factory-toolkit/tools/factory/bootstrap.sh     # --skip-optional leaves groma off PATH
eval "$(~/.local/bin/factory env)"
factory doctor
```

The bootstrap runs on Linux (x64 and arm64, glibc 2.28 or newer) and macOS (Intel and Apple silicon; groma, which is optional, has no Intel Mac build). macOS does not put `~/.local/bin` on `PATH`: the install prints the line that adds it, for your shell profile.

On Windows (x64 and arm64), run the PowerShell bootstrap, in Windows PowerShell or PowerShell 7. It takes the same options. The install prints the line that adds `~/.local/bin` to your user `PATH` (the third line below); run it once, then open a new terminal:

```powershell
git clone --depth 1 --branch v<version> https://github.com/Retucex/AISoftwareFactory factory-toolkit
powershell -ExecutionPolicy Bypass -File factory-toolkit\tools\factory\bootstrap.ps1
[Environment]::SetEnvironmentVariable('Path', "$HOME\.local\bin;" + [Environment]::GetEnvironmentVariable('Path', 'User'), 'User')
# in a new terminal:
factory env --shell pwsh | Invoke-Expression
factory doctor
```

Put the `factory env` line in your PowerShell profile (`$PROFILE`) to have `backlog`, `openspec` and `groma` in every shell; it names no version.

> [!note] macOS and Windows need 0.7.0
> Releases up to 0.6.0 have binaries for Linux only: the bootstrap, the launcher and `factory releases` work on macOS and Windows from 0.7.0.

If you work on the factory CLI itself and have the .NET SDK, build it instead of downloading: `dotnet publish tools/factory/Factory.Cli`, then `tools/factory/factory install`. Doctor then reports the binary as a local build.

This puts the pinned tools (`factory`, `backlog`, `openspec`, `groma`) in a per-user release folder, never in global installs. Details: [distribution.md](distribution.md) §2 and §3.

The install also writes a small **launcher**: a script, `~/.local/bin/factory`, on Linux and macOS, and a copy of the factory binary, `~/.local/bin/factory.exe`, on Windows. With `~/.local/bin` on your `PATH` (most Linux distributions put it there; `factory doctor` says when it is missing), a bare `factory` works in every shell, Git Bash included. In a workspace it runs the toolkit version `factory.yml` names; anywhere else it runs the newest one installed. When a workspace names a version you do not have, it prints how to install it.

`factory` itself needs no `eval` line: its commands find `backlog`, `openspec` and `groma` in the release on their own. Only a shell where you type `backlog`, `openspec` or `groma` yourself needs `eval "$(factory env)"`. That line names no version, so it can stay in your shell profile across upgrades. In a profile it picks the version for the folder the shell starts in; run it again in a workspace on another version.

When the version a workspace or checkout names is not installed (after a version bump on `main`, or on a new machine), `factory env` and the commands that need those tools stop and print the install command to run, by its full path, such as `~/source/AISoftwareFactory/tools/factory/factory install`. Run it as printed; it works where no bare `factory` is on `PATH` yet.

Then set up your AI tool. For Claude Code:

```sh
factory adapter claude-code
```

It writes your user-level Claude Code settings (the old file is kept as `settings.json.factory-backup`): the factory's own skills as the plugin `factory` (they run as `/factory-<verb>`) and the pinned skills as a plugin (they show as `mattpocock-skills:<skill>`), a deny rule for each upstream skill the factory has forked, the session hook and guard from step 4, and read access to your workspaces. Run it again after `factory init` adds a workspace, and after an upgrade. `--remove` takes the hooks, skills and deny rules out. Details: [adapters/claude-code](../adapters/claude-code/README.md).

For GitHub Copilot CLI:

```sh
factory adapter copilot
```

It writes `~/.copilot/settings.json` (the old file is kept beside it) with the same skills, under the same names (`/factory`, `/factory-<verb>`, `/implement`), the session hooks and the guard. Run `copilot update` first if your copy is old: early versions such as 1.0.28 do not read that file. Run it again after an upgrade; `--remove` takes it all out. You can set up both tools on one machine. Details and differences: [adapters/copilot](../adapters/copilot/README.md).

> [!note] Needs a newer release
> `factory adapter copilot` needs toolkit 0.7.0 or newer.

> [!note] Needs a current install
> The hooks run the launcher, so they follow the newest installed release. Set up before the launcher existed, they name one release's folder: `factory doctor` says so, and `factory adapter claude-code` moves them.

### Model tiers

You pick the model of your session, and the factory never changes it. A factory skill or subagent whose work runs apart from your session can ask for a **tier** instead of a model: `fast` for cheap work such as searching, `deep` for hard reasoning. `default` is your session's model. None of today's factory skills asks for `fast` or `deep`, so for now this changes nothing.

Tiers apply in Claude Code only; in Copilot CLI everything runs on your session's model. With Claude Code, `fast` is Haiku and `deep` is Opus. To use other models, add this to the `factory.yml` of your default workspace, then run `factory adapter claude-code` again:

```yaml
tiers:
  claude-code:
    fast: sonnet        # an alias or a full model name; a tier you leave out keeps its model
```

The skills are installed once per machine, so only your default workspace's `tiers:` counts; the command warns when another workspace's differs. `factory doctor` warns when the mapping changed and the adapter has not run since, as after reinstalling a release.

## 2. Set up your workspace

```sh
factory init ~/source/repos/my-factory
```

It creates the workspace if the folder is not one yet: git, Backlog.md, `factory.yml`, `GLOSSARY.md`, `CLAUDE.md`, and the `knowledge/` and `targets/` folders. It then adds the folder to this machine's list of workspaces (`~/.config/factory/workspaces`). The first workspace in the list is your **default workspace**. Review the files and make the first commit yourself.

- `--kind personal|team|org` (default `personal`).
- `--name` (default: the folder name) names the Backlog.md project.

The workspace's own board numbers its tasks `TASK-1`, `TASK-2`. It is for work that is no single repo's: a problem whose repo you do not know yet, work of several repos, and work of none. Each repo you register gets a board of its own, whose IDs name it ([below](#task-ids)).

Running it on a folder that is already a workspace (it has `factory.yml`) changes nothing in it; it only adds the folder to the list. Use that for a workspace you made by hand, and on a second machine: clone your workspace and run the same command. It refuses a folder that has files but no `factory.yml`, so it never turns a product repo into a workspace.

> [!note] Needs a current install
> `init` points the workspace `CLAUDE.md` at the release's copy of the toolkit docs, so run `factory install` again if your release predates TASK-21.

A `team` or `org` workspace is also an OpenSpec store: its `openspec/` holds requirements its repos share (API contracts, compliance). `init` sets up that store, lists it in `factory.yml` with `path: .`, and adds an `architecture/` folder for the [landscape](#see-the-team-or-org-landscape).

To read another workspace's store (your team's or org's shared requirements), list it in `factory.yml` by its git URL instead of a path:

```yaml
stores:
  - id: acme-platform      # name the organisation: an id can mean only one repo per machine
    git: git@host:org/platform-workspace.git
    ref: v2        # optional: a branch or tag
```

Each teammate keeps their own clone wherever they like. `factory doctor` finds it through OpenSpec's registration of the id. If the id is not registered, run `factory doctor` in a terminal: it asks before cloning each store into the factory's `stores/` folder (at `ref:` when given) and registers the clone. `--yes` never clones, since a clone uses your git credentials; it prints the commands instead. If you already have a clone, decline and register it: `openspec store register <folder> --id acme-platform`. Doctor fails when the id is registered to a clone of another repo, because agents would read that repo's specs; it names the fixes. It also fetches each clone (not under `--check`) and tells you how many commits it is behind; it never pulls, so you update the clone yourself when you are ready. The layout is in [distribution.md](distribution.md) §3.

The layout is in [conventions.md](conventions.md) §2.3. Whether the workspace gets a remote is your choice; without one, you cannot use it from a second machine.

## 3. Register a product repo

Registering tells the factory about a repo: where it is, its footprint, and where its specs and tasks live. Nothing happens in a repo until you register it.

Run `factory register` with the repo's folder:

```sh
factory register ~/source/repos/my-product
```

It lists the workspaces on this machine and asks which one, suggesting your default workspace (press Enter for it). Choose the widest workspace that works on the repo: a team repo may belong in a team workspace. `--workspace <folder>` names one without asking; `--yes` takes the default.

The repo's name in the factory is its folder name in lowercase kebab-case (`TeensyPilot` becomes `teensypilot`); pass `--name` to choose another. The name `global` is refused: it marks work that belongs to no repo. Sessions and commands find the workspace that registered a repo by the URL of its `origin` remote, the same in every clone; the SSH and HTTPS forms count as equal. A repo with no `origin` is recognised only by its folder, on the machine that recorded it (below).

<a id="task-ids"></a>**Task IDs.** Every repo gets its own board, and a **short** of at most 5 letters that starts its task IDs, so an ID tells you the repo: `TP-1` is TeensyPilot's. Register takes the initials of a name with several words (`TeensyPilot` and `teensy-pilot` give `TP`), or the first 5 letters of one word (`firmware` gives `FIRMW`), and prints it. To choose it yourself:

```sh
factory register --prefix TEENS ~/source/repos/my-product
```

No two boards of a workspace share a short: when the one it would take is another repo's, register writes nothing and asks for `--prefix`. A repo that has a `backlog/` already keeps it, with its prefix. Choose before the first task, as Backlog.md hides tasks with another prefix. `factory next`, `work`, `view`, `links` and `index` read all the boards; `backlog` itself works on the board of the folder you are in, `targets/<name>/` at `none` and `specs`, the repo at `full`.

`--footprint` says how much of the factory the repo's team lets in ([conventions.md](conventions.md) §2.3). The default is `none`:

| Footprint | What `register` writes |
|---|---|
| `none` | Only in your workspace: the OpenSpec store `targets/<name>/` (listed in `factory.yml`, registered on this machine), `targets/<name>/GLOSSARY.md`, the repo's board `targets/<name>/backlog/`, the skills' config in `targets/<name>/agents/` (tracker, triage labels, domain, standards), `knowledge/repos/<name>.md` and the groma map `targets/<name>/groma/`. In the product repo, only a `.groma` symlink to that map, listed in `.git/info/exclude` so it is never committed; with `--no-map` (below), nothing. |
| `specs` | `knowledge/repos/<name>.md` and the repo's board `targets/<name>/backlog/` in the workspace; in the repo, `openspec/`, `GLOSSARY.md`, `docs/agents/` (triage labels, domain, standards) and the groma map `groma/` (with the block `groma init` adds to `AGENTS.md`). The board is in your workspace, so there is a tracker doc only when the team has its own tracker (`--tracker`, below). |
| `full` | As `specs`, but with the board in the repo's own `backlog/`, and a tracker doc for it. |

**The team's issue tracker.** If the team keeps its work in GitHub Issues, say so when you register:

```sh
factory register --tracker github ~/source/repos/my-product
```

GitHub then owns the status of that repo's work. The skills' tracker doc tells agents to create, list, label, comment on and close issues with `gh`, and the repo's board in your workspace holds only working copies: a task per issue being built, with the issue's URL in its references. The pull request says `Fixes #12`, so merging it closes the issue. Everything agents do there appears under your GitHub login, and teammates see ordinary issues, comments and pull requests.

- You need [gh](https://cli.github.com), logged in (`gh auth login`). The factory neither installs nor checks it. For GitHub Enterprise, set `GH_HOST` to your host.
- The issues are taken to be in the repo `origin` names. For a fork, or an SSH host alias, name the project: `--tracker-project github.com/upstream/my-product`. Register prints the one it uses.
- At `none` the tracker doc goes in your workspace; at `specs` it goes in the repo's `docs/agents/`. At `full` the repo's own `backlog/` owns status, so register refuses another tracker.
- The repo doc records the choice as `tracker:` and `tracker_project:`. To change it at `none`, edit those two keys, commit, then run `factory refresh`.
- To see what GitHub says about an issue or pull request: `factory issue <url>` prints its title and state as JSON, with an issue's labels, or a pull request's review and the issues it closes.

Azure DevOps Boards, Jira and GitLab Issues are planned (TASK-75, TASK-76, TASK-77).

> [!question] Guess
> At `specs` and `full`, what goes in the repo was chosen without a team to ask: `openspec init --tools none` (no AI tool files), and no tracker doc at `specs` without `--tracker`. Revisit when a team first adopts the factory at `specs`.

**The map.** When groma is installed, register also sets up the repo's architecture map: `groma init`, then each scanner `groma scanner discover` recommends, at exactly the version `factory.lock.yml` pins (a scanner the lockfile does not pin is named and left out), then a first `groma scan`. At `none` it undoes what `groma init` writes to the repo's `AGENTS.md`, so the repo shows no change. It passes on scanner errors: a scanner that cannot parse one file adds nothing at all, so add that file to the scanner's `exclude` list in the map's `config.json` and run `factory map <name>`. groma would move a scanner to a newer release in the background after each scan, so register turns that off (`automaticUpdates: false` in the map's `config.json`) and sets back any scanner already moved. Without groma, register skips the map and says so; run `factory map <name>` once groma is installed. An existing `groma/` in the repo is kept.

**No map.** To leave the map out, pass `--no-map`:

```sh
factory register --no-map ~/source/repos/my-product
```

At `none`, register then changes nothing at all in the repo's folder, `.git/info/exclude` included. The cost: with no map to look things up in, agents find their way by searching and opening files, so they read more code and use more tokens. By default a repo gets its map, and at `none` git never shows the link to it. The repo doc records the choice as `map: none`, so `factory map` with no repo skips the repo and `factory index` does not ask for a map. To get the map later, run `factory map <name>`: it sets the map up as register would and takes the key out of the repo doc.

**A repo with no `origin`, or one that moved.** Register records on this machine where each repo is checked out. A repo with no `origin` is found by that record alone, its worktrees included, so tell the factory when you move its folder, or when you use it on a second machine:

```sh
factory register ~/new/notes --name notes
```

With the name of a repo that is already registered and no options but `--workspace`, register only records the new path; the workspace's files stay as they are. It does so when the repo there has the registered `origin`, or when neither has one and nothing is left where the repo was recorded; otherwise it refuses and says why, so a name never passes to another project. In a moved folder, `factory next` and the other commands name this command. When such a repo gets an `origin`, only that counts from then on: `factory index` warns and gives the URL to put in the repo doc's `resource:`.

**A folder of repos.** On a new machine, or with many repos in one folder, register them together:

```sh
factory register --all ~/source/repos
```

It finds the git repos below the folder, at any depth, that no workspace on this machine registers. It leaves out workspaces, worktrees and repos inside another repo, and does not follow links. After asking for the workspace, it registers each repo you picked there, at `none`, as `factory register <repo>` would. You pick them in a checklist where nothing is ticked at first, since such a folder often holds other people's projects too: type numbers to tick or untick (`1 3-5`, `all`, `none`), then press Enter on an empty line to confirm. Enter with nothing ticked registers nothing.

- `--yes` skips the checklist, registers every repo found and takes the default workspace unless `--workspace` names one. Run without a terminal, as an agent does, and without `--yes`, the command only lists the repos.
- `--no-map` leaves out every map, so no repo in the folder is changed.
- A repo that cannot be registered, for instance because another has the same short, does not stop the others. The end of the output names each with the reason, and the command exits non-zero. When two repos have the same folder name, register the second by itself with `--name`; when they would have the same short, with `--prefix`.
- For `specs`, `full` or `--tracker`, register the repo by itself.

**Tasks on the map.** At `full`, where the board is in the repo, register also adds groma's Backlog.md work source (`groma plugin add backlog`), so the map shows tasks beside the components whose files they changed. A task appears once its modified files are recorded, which agents do as they work (`backlog task edit <id> --modified-file <path>`). At `none` and `specs` the repo's board is in your workspace, where groma cannot read it from the repo, so those maps show no tasks. To take tasks off a map, run `groma plugin remove backlog` in its repo: `factory map` never adds it back to a map that exists, though `factory index` keeps warning that it is missing.

It never overwrites a file that is already there, and refuses a repo that some workspace on this machine has registered already, except to record its checkout again. Then commit the workspace; at `specs` and `full`, send the repo's new files through the team's normal review.

**In Claude Code:** `/factory-register <path>` looks at the repo, asks who its team is, which workspace it belongs in and what footprint the team agreed to, then runs `factory register` and completes the repo doc. Use it when you are unsure of any of those; the command alone does the same writing.

### Move a repo to another footprint

To take the factory's files out of a repo that is at `specs` or `full`:

```sh
factory footprint teensypilot none
```

Its specs, open changes and archive, glossary, playbook and map go to `targets/<name>/` in your workspace, the skills' config is written there for `none`, and groma's block goes out of the repo's `AGENTS.md` or `CLAUDE.md`. From `specs`, its board stays where it is, in `targets/<name>/`, and so does a team tracker. From `full`, [the board moves too](#the-board-to-and-from-full). The command commits nothing:

1. **In the workspace,** review the changes and commit them. The new footprint holds as soon as the command ends.
2. **In the repo,** the checkout is on a new branch, `factory-footprint-none`, with the removals uncommitted. Review and commit them, push the branch and open a pull request. It only removes files that are no longer used, so it can wait for the team's review.

The move starts from the remote's default branch, which it fetches first, not from your local copy of it. `--no-map` gives up the repo's map instead of moving it, and so leaves nothing at all in the repo's folder; the repo doc then says `map: none`.

It refuses, and changes nothing, when:

- the repo's checkout or the workspace has uncommitted changes, untracked files included;
- a task of the repo is in progress, also in another worktree or on another branch of the repo that holds the board (an open change nobody works on is no obstacle, it moves too);
- this machine has no checkout of the repo, or the remote cannot be fetched;
- the workspace is on another toolkit version than the command: run `factory refresh` first;
- the skills' config in the repo was edited, and there is no terminal to ask in. In a terminal it shows the edits and asks before dropping them. A `playbook.md`, or any other file you added there, moves unchanged.

**Into the repo.** Once the team has agreed to keep the specs beside the code, a repo at `none` moves to `specs` with the same command, run twice. A team that also wants its board in the repo takes it to `full`, from `none` or `specs`, in the same two steps ([below](#the-board-to-and-from-full)). In between, the workspace stays in charge: the footprint, `factory next`, and the specs and board in `targets/<name>/` are as they were.

1. **Prepare.** `factory footprint teensypilot specs` puts the specs, open changes and archive, glossary, playbook and map on a new branch of the repo, `factory-footprint-specs`, uncommitted. It writes the skills' config there for `specs` and has groma add its block to the repo's `AGENTS.md` or `CLAUDE.md`. In the workspace it only writes a record of the move, `.factory/moves/<name>`: commit it. Review and commit the branch, push it, and have its pull request merged.
2. **Finish.** After the merge, run the same command again. It checks that the default branch has the files, sets the footprint, and removes what moved from `targets/<name>/`, the store and the `.groma` link. After a move to `specs`, `targets/<name>/` holds only the board. Review the workspace and commit it. Run before the merge, it says that the files are not on the default branch, and changes nothing.

- **When the workspace's copies changed in between,** the second run shows the differences and stops, because finishing removes those copies. Bring the changes to the repo's default branch yourself, then answer yes, or pass `--yes` where there is no terminal.
- **To give the move up,** run the command with the footprint the repo has now, `factory footprint teensypilot none`. It forgets the move and names the branch, for you to delete.
- It refuses for the reasons above, and also when the repo already has an `openspec/`, a `GLOSSARY.md` or another file where the move would write.
- Until you finish, groma does not work in a checkout that is on the branch, or has the merge: it finds both `groma/` and the `.groma` link there. It works again after the second run. A checkout on another machine keeps a dead `.groma` link, which does no harm; delete it when you like.

#### The board, to and from `full`

A repo's board moves whole, as its specs do: `targets/<name>/backlog/` in your workspace at `none` and `specs`, `backlog/` in the repo at `full`. Finished and archived tasks, decisions, drafts, docs and milestones go with it, and **no ID changes**: `TP-14` stays `TP-14`.

- **Out of `full`**, the board is in your workspace as soon as the command ends, and the branch removes the repo's `backlog/`. To `specs` only the board moves: the specs, glossary and map stay in the repo.
- **To `full`**, from `none` or `specs`, it takes the two runs above. Until the second, keep working on the board in your workspace; what you change there after the first run is shown by the second, as for specs. The first run also prints what `factory index` will say of the board in the repo.
- **Paths** in the references and documentation of open tasks are updated where they differ in the new place (`agents/` is `docs/agents/` in the repo). Finished tasks keep theirs.
- **The prefix stays too.** When another board of the workspace has the same one, as a team's own board may, the command warns: say whose task you mean.
- **In a workspace older than these boards,** the repo's tasks and decisions on the workspace's own board stay there, and the command names the open tasks. Finish them there.
- It refuses when there is a `backlog/` already where the board goes, or when the board's Backlog.md commits by itself (`auto_commit`).
- A repo whose tasks are in the team's own tracker cannot move to `full`, where the repo's `backlog/` would own their status. Use `specs`, which keeps the tracker.

**In Claude Code:** `/factory-footprint <repo> <none|specs|full>` asks who else works in the repo, and runs the command only once someone who can speak for them has agreed, up or down. Then it tells you which branch to review, what is left for you and what the command warned about. Type it again after the merge to finish a move into the repo, or to give it up. It commits, pushes and opens a pull request only when you ask. When the command has a question for you, about edited skills' config for instance, you answer it in your own terminal.

### Say how you test, release and operate: the playbook

How your software is tested, released and operated is yours to say, in a `playbook.md`. Write it in your own words and link whatever you want used: scripts, skills, CI jobs, docs. It has no required structure; one sentence is a complete playbook. Agents read it before testing, releasing or taking up production work ([workflow.md](workflow.md) §1).

Where it goes:

| For | File |
|---|---|
| One repo at footprint `none` | `targets/<name>/agents/playbook.md` in your workspace (the repo shows no change) |
| One repo at `specs` or `full` | `docs/agents/playbook.md` in the repo, sent through the team's normal review |
| Every repo in the workspace | `playbook.md` at the workspace root: the default, and a repo's own playbook wins where the two differ |

An example that links a script and a skill:

```markdown
# Playbook

- **Test:** the CI runs the tests on each pull request; don't run the slow suite locally.
- **Release:** merging to main deploys to staging; do that freely. To release to production,
  run `scripts/release.sh <version>`, then use the `release-notes` skill to write the notes.
  Ask me before running the script.
- **Operate:** production bugs come in as GitHub issues labelled `bug`; take them as tasks.
  The platform team handles incidents.
```

What it changes:

- An action the playbook clearly allows (above, deploying to staging) needs no ask. Anything it does not mention keeps the ask-first rule.
- It never widens the repo's footprint or overrides the team's rules: if it says "push to main" and the team requires pull requests, the agent opens a pull request and tells you about the conflict.
- With no playbook, or for a stage it leaves out, agents do the default: tests as the change's specs ask, archiving the change at release, and production work entering as tasks. They deploy and monitor nothing, and never stop only because there is no playbook.
- Where it is silent on something the work needs (say, how versions are numbered), the agent asks and offers to add your answer. A preference you give in a session ("from now on, deploy to staging after each merge") goes into the playbook in that session.
- When an agent finds itself repeating the same steps, it offers to turn them into a script or skill linked from the playbook, and writes one only if you say yes.

Workspaces made before this rule get it with `factory refresh`.

**In Claude Code:** `/factory-playbook [<repo> | workspace]` writes the playbook with you, if you would rather not start from a blank page. It reads the repo's CI, release scripts and contributing guide and tells you how the repo seems to test and release. Then, for test, release and operate in turn, it offers common flows, the best fit first, filled in with the jobs and scripts it found, and always "describe it yourself" and "skip". A skipped stage stays out of the playbook, so the default applies there. It shows you the playbook before writing it to the place in the table above. Run it again to change one stage: the rest of your text stays as it was. `/factory-register` offers it once, after registering; it is never needed.

### Refresh a repo's map

`factory map` keeps a registered repo's groma map current. Run it after a change to the repo's structure merges (a new project, module or service):

```sh
factory map teensypilot      # one repo, by its name
factory map .                # the repo you are in, by its checkout
factory map                  # every registered repo checked out on this machine
```

It sets up the map if the repo has none (as register would), turns off groma's automatic scanner updates, sets each scanner to the version `factory.lock.yml` pins, scans, and sets back any scanner the scan moved. Scanner errors are passed on, as in register. groma runs in the repo's checkout, and a repo doc holds no local path, so the factory records where each repo is checked out on this machine in `~/.config/factory/checkouts`: register records it, and so does `factory map <path>`. On a machine where a repo was registered elsewhere, run `factory map <path to its checkout>` once. With no repo, it names each repo it skipped: those with no checkout known here, and those registered with `--no-map`. It needs groma (`factory install`).

`factory index` checks every registered repo's map it can read (at `none` always, since the map is in the workspace; at `specs` and `full` only where this machine has the repo checked out) and warns:

```text
  warn  map: teensypilot: no groma map; run: factory map teensypilot
  warn  map: teensypilot: map scanner csharp is @groma/scanner-csharp@0.2.4, not the lockfile's @groma/scanner-csharp@0.2.3; run: factory map teensypilot
  warn  map: teensypilot: the map lists no work source, so it shows no tasks; run in /home/me/src/TeensyPilot: groma plugin add backlog
```

The last is given only where the board is in the map's repo (footprint `full`, and the workspace's own map), for a map set up before the factory added the work source or one it was removed from. These are warnings: `factory index --check` still passes. A map does not record when it was last scanned, so index cannot tell a stale map; refresh it with `factory map` when the repo's structure changes.

### Map the workspace's own code

A workspace usually holds only knowledge, backlog and specs, so it has no map. When it holds code of its own (this toolkit holds the factory CLI), map it from its root:

```sh
factory map .                # at the workspace's root
```

It sets up `groma/` at the root as for a repo (pinned scanners, the Backlog.md work source so your tasks show on the map, `automaticUpdates: false`, a first scan) when `groma scanner discover` recommends a scanner, and leaves out the block `groma init` adds to `AGENTS.md` or `CLAUDE.md`, since the workspace's `CLAUDE.md` already says how to use maps. When groma recommends no scanner, it says the workspace has no code groma can scan and writes nothing. After that, `factory map` with no repo rescans the workspace's map along with the repos', and `factory index` warns about its off-pin scanners and a missing work source (`map: workspace: ...`); a workspace with no map gets no warning. Commit `groma/` with the workspace; groma keeps `groma/.groma-state/` out of git itself. Name its elements `groma:<element-id>` in tasks.

### See the team or org landscape

In a team or org workspace, type `/factory-landscape` to see which systems use which. It reads the groma map of each registered repo and writes one `system` doc per system in `architecture/`: what it is, what it uses and what uses it. `knowledge/index.md` lists them under Systems. Run it again after maps change.

- **It writes only in the workspace.** Each doc has a generated block between two `landscape` comments, and a new run replaces only that. Your notes outside the block stay, and so does a `title` or `description` you changed.
- **It shows only what the maps show.** A fresh scan often has no relationships to other systems: add them in the repo's map (`groma add external`, `groma add relation`) and run the skill again. An external system whose name equals a registered system's becomes a link. A near match is marked as a guess: write what it is below the block, and the next run uses it.
- **It names the repos it skipped** (no map, an empty map, or no checkout on this machine) with the command that fixes each. What those repos' maps said last time stays. A map at footprint `none` is in the workspace, so it needs no checkout.

It also lists systems that are gone from the maps, for you to mark `status: retired`, and relationships with no `interface` doc yet.

## 4. Start a session

A session must see your workspace's instructions, or skills write factory files into the product repo.

Once the adapter is set up (step 1), start Claude Code wherever you work, including in the product repo:

```sh
cd ~/source/repos/my-product && claude
```

What the session gets depends on the folder it starts in:

| You start in | The session gets |
|---|---|
| A registered repo | The instructions of the workspace that registered it (found by the repo's `origin` URL or, with no `origin`, by its recorded checkout), the repo's doc and footprint, and the notices that apply to it |
| Your workspace | Its instructions, which the AI tool loads itself, and all its active notices |
| A folder that is in no repo and has registered repos checked out below it, such as `~/source/repos` | The instructions and all the active notices of the workspace those repos resolve to, its repos with where each is checked out, and the names of other workspaces with repos there ([below](#which-workspace-a-command-uses-outside-a-repo)) |
| Any other folder outside a repo, your home folder included | A short pointer: each workspace with its repos and its `factory next` command, and what to read before working on one. No instructions and no notices |
| A repo nobody has registered | Nothing |

At footprint `none`, a guard refuses new factory files (specs, tasks, glossary, ADRs, skill config) in the product repo, and the agent writes them in the workspace instead. See [distribution.md](distribution.md) §5.

Starting in the workspace still works too: `cd ~/source/repos/my-factory && claude --add-dir ~/source/repos/my-product`.

With Copilot CLI, start `copilot` instead; the same hooks run. The first time a session in a product repo reads your workspace, Copilot asks for access to the folder: allow it, and let it remember. For a one-off run, pass it yourself: `copilot -p "..." --add-dir ~/source/repos/my-factory`.

> [!note] Today
> Checked in print mode (`claude -p`). The check in an interactive session, and after `/clear`, is TASK-5.

### Temporary instructions

A **notice** is a short instruction that holds for a while, such as "build for Linux only until TASK-41". Add one from your workspace or a registered repo:

```sh
factory notices add "Build for Linux only" "Build and test for Linux only. macOS and Windows wait for TASK-41." --until TASK-41
factory notices deactivate build-for-linux-only   # switch it off; activate switches it on again
factory notices rm build-for-linux-only           # delete it
```

`factory notices add --help` lists the options and says what makes a good notice. `add` refuses a notice `factory index` would reject or that would have ended already. `activate` refuses one that has ended: change or remove its `until` or `expires` first.

Each notice is a file in your workspace, `knowledge/notices/<id>.md`, which you can also write or edit by hand:

```markdown
---
type: notice
title: Build for Linux only
status: active
until: TASK-41        # optional: ends when the task is Done; or change:<name>, when it is archived
expires: 2027-03-01   # optional: the last day it applies
repos: [my-product]   # optional: only in these repos; leave out for all
---

Build and test for Linux only. macOS and Windows wait for TASK-41.
```

It ends on its own when the task is Done, the change is archived or the date has passed. With neither `until` nor `expires`, it holds until you set `status: inactive`.

With an adapter set up, a session loads the active notices when it starts, and again after `/clear` or a compaction. A session in a registered product repo gets the ones that apply there. A session started in your workspace, or in a folder of registered repos, gets all of them, those with `repos` labelled. In any other folder it gets none. After upgrading from a toolkit without notices, run `factory adapter claude-code` again to add the hook.

To see them yourself:

```sh
factory notices              # the active notices for the repo or workspace you are in
factory notices list         # the active ones, with what each waits on
factory notices list --all   # the inactive ones too, with the reason
```

`factory index` fails when `until` names a task that is not on the board or a change that does not exist (a typo, or a task you archived), since the notice would never end. It also warns, still passing under `--check`, about notices you can delete and about ones that cost every session too much:

```text
  FAIL  knowledge/notices/x.md: until names TASK-4l, which is no task on the board
  warn  notices: knowledge/notices/y.md: inactive (TASK-41 done), safe to delete
  warn  notices: knowledge/notices/z.md: its body is 412 characters; keep it to 300, since every session loads it
  warn  notices: 11 are active; keep to 10, since every session loads them
```

It never deletes a notice.

### Which workspace a command uses outside a repo

`factory next`, `notices`, `links`, `index` and `view` also run in a folder that is in no git repo and no workspace. Without `--workspace <folder>`, all five use the same workspace there:

| You run it in | It uses |
|---|---|
| A folder with registered repos checked out below it, at any depth, such as `~/source/repos` | Your default workspace if it registers one of them, else the first on the machine's list that does |
| Any other folder, your home folder and those above it included | Your default workspace |

That includes writes: `factory notices add` writes the notice in that workspace, and `factory index` rebuilds its index. The first line of the output names the workspace's folder; with `--json` that line goes to standard error, and `factory view` shows the folder in its title. With no workspace listed, they fail and name `factory init`. Only checkouts the machine has recorded count (`factory register` and `factory map <path to its checkout>` record one), and only while they exist. In a repo no workspace registers, no workspace is used.

### Work on a task from any folder

A session's instructions and notices follow the folder it started in. When the task belongs somewhere else, `factory work` gives what that task needs:

```sh
factory work WS-12                 # from any folder
factory work TASK-1 --repo pilot   # when several boards have a TASK-1
```

It prints the task's repo with its footprint, repo doc and checkout on this machine; where that repo's specs, glossary and skills' config are; the folder to run `backlog` in; and the notices in force for the repo. It gives the path of the workspace's `CLAUDE.md` for the agent to read if it is not loaded. A task labelled with several repos gets all of that for each, and one labelled with none gets the workspace. For a task labelled `global` it says `The task is global: it belongs to no repo`, and gives the workspace's folder and only the notices that apply everywhere. In a checkout of the task's repo, a worktree included, it uses that one, else the recorded one. It changes nothing: setting the status stays with `backlog task edit`.

It looks on the current workspace's board and those of its repos, then in the other workspaces on this machine. When several tasks have the ID it lists them, each with the command that picks it, and fails. `--repo <name>` limits the search to one repo's tasks (`--repo workspace`: to the workspace's own board) and `--workspace <folder>` to one workspace.

Agents run it themselves: the workspace `CLAUDE.md` and `/factory` tell them to before they work on a task. An existing workspace gets that rule with `factory refresh`.

## 5. Take an idea to a merged PR

The flow, in short (full version: [workflow.md](workflow.md) §2 and §9):

1. **Not sure what's next?** `/factory` says where you are and what to type. In a terminal, `factory next` lists the tasks in progress, the ready ones and the changes waiting on you. Neither changes anything. What `factory next` covers depends on where you run it:
   - **In a workspace** (or anywhere with `--workspace <folder>`): the workspace's board, the board of each registered repo (in the workspace's `targets/<repo>/`, or at `full` in its checkout), the changes in the workspace's stores, and those in the checkouts of repos at `specs` and `full`. The boards make one list, by priority.
     - A task from a repo's own board has the repo's name beside its ID, and the last lines give the folder to run `backlog` in for each board.
     - `--limit` caps the ready tasks over all boards. When it hides some, a `Ready by repo` line counts them per board.
     - `--label <repo>` selects every task on that repo's own board, the workspace's tasks with that label, and that repo's changes.
     - A change from a repo's checkout has the repo's name beside it. Once all its slices are done, the line gives the folder to run its commands in.
     - A repo at `specs` or `full` with no checkout recorded on this machine, or whose board or changes cannot be read, is named as skipped. `factory map <path to its checkout>` records a checkout.
   - **In a registered repo:** that repo's work only. At footprint `full` that is its own board and changes, at `specs` its board in `targets/<repo>/`, the workspace's tasks labelled with the repo's name, and the changes in the repo; at `none` those tasks and the changes in the repo's store in the workspace. It reads the checkout or worktree you are in.
     - When the workspace's other registered repos have ready tasks, the last line gives their number: `2 tasks ready in other repos. To list the whole workspace: factory next --all`. It counts the ready tasks on the boards of the other repos, and those on the workspace's board labelled with another repo's name. With `--label`, it counts only the tasks with that label.
     - The same line counts the ready tasks labelled `global`: `2 tasks ready in other repos, and 1 global task.`, or `1 global task ready.` when no other repo has one.
     - A repo whose board cannot be read, or with no checkout recorded on this machine, is left out of the number. `--all` names it as skipped.
     - `--all` lists what `factory next` lists in the workspace, and its first line names the workspace's folder.
   - **Outside any repo:** the workspace of the repos below the folder, else the default workspace ([§4](#which-workspace-a-command-uses-outside-a-repo)). The first line names it.
   - **In a repo no workspace registers:** nothing; it names `factory register`.
2. **Write the idea** as a doc in `knowledge/ideas/` from [templates/idea.md](../templates/idea.md), or let the next step write it from what you say.
3. **Shape it:** `/factory-grill <idea>` reads the specs the idea touches, interviews you, and writes the result to the idea doc's Requirements. It keeps the glossary and decisions up to date as it goes (`factory-glossary`, which also loads on its own when you settle a term or a decision).
4. **Accept it:** `/factory-promote <idea>` writes the OpenSpec change: a proposal and its delta specs, validated. For a new product it first creates and registers the repo, asking before it creates a remote. The change goes where the repo's specs are. A **global** change, one that belongs to no registered repo, goes in the workspace's own `openspec/`; a personal workspace has none until its first global change, when `/factory-promote` creates it.
5. **Slice it:** `/factory-slice <change>` proposes small end-to-end tasks, checks them against the specs and, once you approve, puts them on the board. Slices of a global change also get the label `global`, unless the workspace has no registered repo.
6. **Build:** `/implement` with the ready tasks (`backlog task list --ready`). It runs TDD and review inside.
7. **Open the PR** in the product repo as normal. Code, comments, commits and the PR describe the behaviour, never workspace task IDs or the factory.
8. **Release:** `openspec archive <change>` merges the change into the living specs, then `factory relink <change>` points its tasks at the archive folder. Where the specs are in the product repo, do both on the change's branch, so its last PR carries them ([workflow.md](workflow.md) §2).

A change that changes no requirement (a fix, a refactor, a dependency bump) takes the fast lane: one task, no OpenSpec change. The agent applies this test before building a task: if the task changes a requirement and names no change, it asks you (a `Q:` comment and `needs-info`) instead of building it.

`factory index` keeps OpenSpec honest along the way: it validates every store (`openspec validate --all`), failing under `--check`, and names each change whose slices are all Done, so it gets archived. It also checks that each decision and the change that builds it name each other: the proposal's `Decisions:` line (the first line of What Changes) and the decision's Related list (`change:<name>`). A one-sided link, a `Decisions:` line naming a decision that does not exist, and a Related entry shaped like an ID (`TASK-7`, `decision-3`, `change:x`, `spec:x`, a `knowledge/` path) that names nothing are warnings, failures under `--check`.

It also warns about each open task with no acceptance criteria: `tasks: TASK-7 has no acceptance criteria; add one with backlog task edit TASK-7 --ac "<criterion>"`. This one still passes under `--check`. Maps, their decision tasks and tasks labelled `needs-triage` are skipped. What a good criterion looks like is in [templates/task.md](../templates/task.md).

**Say whose each task is.** A repo's tasks go on its own board. On the workspace's board, label every task with the names of its repos when it has several, or `global` when it belongs to no registered repo, such as a tool upgrade or research for all of them. Once the workspace has a registered repo, index warns about an open task with neither, about one with both, and about one that belongs to a single repo with a board in `targets/<repo>/`, and says what to do. This passes under `--check` too, so a board with older tasks keeps working. Docs, decisions and changes need no label: a doc with no `repos`, a decision whose title does not start with `<repo>:`, and a change in the workspace's own `openspec/` count as global ([conventions.md](conventions.md) §5).

**Repos at `full`** keep their own board and changes, so index also runs these checks there, in the checkout this machine has recorded (`factory register` and `factory map <path>` record it), and starts each line with the repo's name (`links: pilot: ...`). A repo it has no checkout of is named as skipped. You can run `factory index` in the repo too: it checks the workspace that registered it. An idea whose `change:` names no change, in the workspace or in those repos, is a warning, and a failure under `--check`.

And it warns, passing under `--check`, about a task whose documentation names a file that does not exist. The usual cause is an archived change, whose folder moved; the warning then names the fix:

```text
  warn  tasks: TASK-7's documentation openspec/changes/add-imu/proposal.md does not exist: change add-imu is archived, so run factory relink add-imu
```

Where there is a groma map, it also looks up the code each living spec names on its `Code:` line (conventions §5.1), and warns about an element the map does not hold: `map: spec:links names groma:workgraph on its Code: line, which is not on the map; run factory map ., or correct the line`. Rescan if the code is new, correct the line if it was renamed or removed. This one passes under `--check` too.

`factory index --review` runs the same checks, then lists **candidates**: items that may be missing a link or be out of date, for you or an agent to check by hand. Candidates never change the exit code, and `--check` never lists them. Each comes with the `factory links` commands that look closer. With `--json` it prints them as one JSON document (`kind`, `items`, `reason`, `look`) and sends the usual lines to stderr. It lists:

- an accepted decision whose Related list names no `change:` and has no `- no change: <why>` bullet. Add the change that builds it, or the bullet saying why none does.
- a Done task labelled `decision` that no decision's Related list names: record the decision, name the task in the decision it led to, or, when its answer was no decision, take the label off ([workflow.md](workflow.md) §6).
- a change, active or archived, whose proposal has no `Decisions:` line.
- a `> [!question] Guess` callout, in any `.md` file outside `backlog/`, that names a task now Done: check the guess, then drop the callout or say what is still unchecked.
- a knowledge doc that no task, decision, change proposal or other knowledge doc cites by path or in its `sources:`, and that names no task or change itself (repo docs and notices are skipped).
- a Done task with no change label whose commits (by its ID in the message) touch the code of a living spec, made after the spec was added. A spec names its code as groma elements on a `Code:` line of its Purpose (conventions §5.1); a spec with none is skipped. It is a fast-lane test after the fact: if the task changed what the spec requires, update the spec through a change; if it kept or restored specified behaviour, leave it.

## 6. See how things link

`factory links <id>` shows one item and everything linked to it, each with the command that opens it in its own tool. The item can be a task or decision ID, a change name, a spec id, a knowledge doc (`research/x` or `knowledge/research/x.md`), a notice (`linux-only`), a repo name or a groma element (`groma:<id>`, or `groma:<repo>/<id>` for a repo's map):

```sh
factory links TASK-56            # parent, subtasks, dependencies, its change, repo, docs, references
factory links pilot2-flight-core # the change's tasks, specs, idea doc and repo
factory links teensypilot        # the repo's tasks, changes and specs
factory links decision-12        # what the decision's Related list names
factory links spec:links         # the changes that touch the spec, and their tasks
factory links groma:teensypilot/imu-driver  # the tasks that name this element
```

If a name matches more than one item, prefix it with its kind (`spec:motor`) or pass `--repo <name>` (`--repo .` for the workspace's own board and store). It only reads, and reads Backlog.md and OpenSpec through their JSON commands and groma through `groma view`; the one exception is an archived change's `specs/` folder names, since OpenSpec cannot show an archived change ([conventions](conventions.md) §5.2).

**In a registered repo,** `factory links` reads the workspace that registers the repo. The first line of the output names the workspace's folder (on standard error with `--json`): run the commands it prints there, and read its paths from there. It never reads a board or `openspec/` in the repo itself, so what it finds depends on the footprint:

| Footprint | In the repo, `factory links` |
|---|---|
| `none` | Shows every item, since the repo's tasks, changes and specs are all in the workspace |
| `specs` | Shows the workspace's items, the repo's tasks included. A change or spec that is only in the repo is not found, and the message says so |
| `full` | Shows the workspace's changes, specs and docs. It refuses a task or decision ID, since the repo's board may have the same one, and names the `backlog` command that shows the repo's item. For the workspace's item, add `--workspace <folder>` |

In a repo no workspace registers, it fails and names `factory register`.

Some links need a fixed form, set in [conventions](conventions.md) §5.1: a decision lists its tasks, changes and docs under a `### Related` heading at the end of its Context (written with `backlog decision edit <id> --context`); a task names a groma element in its references as `groma:<id>` or `groma:<repo>/<id>` (`backlog task edit <id> --add-ref groma:<repo>/<id>`), and `factory links` checks it with `groma view <id> --plain`; an archived change shows the specs it changed; a knowledge doc cites each workspace item whose path is a `resource` in its `sources:`.

`--json` prints a versioned shape, for agents and scripts:

```json
{
  "schemaVersion": 1,
  "kind": "links",
  "item": { "kind": "task", "id": "TASK-56", "title": "...", "status": "In Progress", "repo": null, "open": "backlog task view TASK-56" },
  "links": [
    { "relation": "needed-by", "kind": "task", "id": "TASK-60", "title": "...", "status": "To Do", "repo": null, "open": "backlog task view TASK-60" }
  ]
}
```

- `kind`: `task`, `decision`, `change`, `spec`, `doc`, `notice`, `element` (a groma element), or `reference` (a task reference that is not a knowledge doc or groma element, such as a URL or a file, or a decision's Related entry that names nothing in the workspace).
- `relation`, from the item's side: `parent`, `subtask`, `depends-on`, `needed-by`, `change`, `spec`, `task`, `decision`, `repo` (the repo's `repos/` doc), `doc`, `notice` (one whose `until` names this task or change), `element`, `cites` (an item in this doc's `sources:`), `cited-by` (a doc whose `sources:` name this item), `reference`.
- `repo`: the repo whose `targets/<repo>/` holds a change, spec, groma element, or a task's or decision's board; `null` for the workspace's own store and for other kinds.
- `via`: on a spec's `task` links, the change the task came through: the task is labelled with it, and its deltas touch the spec. Worked out on each read; other links have no such field.
- `reason`: why an inactive notice is inactive (`TASK-41 done`); other items have no such field.
- `status`: the owning tool's status; `active` or `inactive` for a notice, as it is now rather than as its file says; `archived` for an archived change, `proposed` for a spec an active change adds, `not found` for a spec an archived change named that is gone or a groma element its map does not have, `no map` or `not checked` for a groma element whose map is missing or groma is not installed, `not on the board` for a task ID that no task has.
- `open`: run it from the workspace root; for a doc it is the file's path, and for an archived change the path of its `proposal.md` (OpenSpec cannot show an archived change).

A new field may be added without changing `schemaVersion`; a renamed or removed one changes it.

### The work view

`factory view` browses the same links in the terminal: the workspace's items on the left; on the right, the selected item, its links, and its full text rendered as Markdown. It reads through the same join as `factory links`, so for the workspace's own items it shows what `factory links` would; it adds what the repos keep in their own checkouts (below), which `factory links` leaves out. The text appears once the selection rests, so holding an arrow key does not wait on each item. It comes from the owning tool: `backlog task view --json` and `backlog decision view --json`, `openspec show` for specs and active changes, `groma view --plain` for groma elements, and the file for knowledge docs and file references. OpenSpec cannot show an archived change, so for one the view reads its archive folder: the proposal, the design if there is one, then each delta spec under its spec's name ([conventions](conventions.md) §5.2). Tasks show their priority in a column next to the status; docs show what suits their type (below), and notices what ends them, or why they are inactive. Colours follow the [Rosé Pine](https://rosepinetheme.com/palette/) palette: IDs in iris, kinds in pine, link relations in rose, labels in foam; to-do statuses in foam, in-progress in gold, done in pine, with done titles dimmed; high priority in love, medium in gold, low in subtle. It needs a terminal with 24-bit colour. Run it from the workspace, from a registered repo's checkout, from a folder outside any repo ([§4](#which-workspace-a-command-uses-outside-a-repo)), or with `--workspace <dir>`; it needs an interactive terminal, so agents and scripts use `factory links --json` instead.

The view shows the items of **All**, **Global** or one registered repo, and the top bar starts with the choice (`repo All`). `R` opens the choices with the number of open tasks of each; `[` and `]` step through them. Every list and count follows the choice; filters, sort and the selected item stay where they can.

| Choice | Shows |
|---|---|
| All | Everything, the repos' own boards and specs and tasks that name no repo and are not `global` included |
| Global | What belongs to no repo: tasks labelled `global`, docs with no `repos`, decisions whose title names no repo, and the workspace's own `openspec/` |
| A repo | What is on its own board, tasks with its name as a label, docs that name it in `repos` and its repo doc, decisions titled `<repo>: ...`, and the changes and specs in `targets/<repo>/`, or what it keeps in its own checkout. In the notices list, also the notices for every repo |

In a registered repo's checkout the view opens on that repo, in the workspace that registers it, and shows that workspace's folder in its title. Anywhere else it opens on All. `factory view --repo <name>` opens it on another repo. The choice is not remembered. In a repo no workspace registers, it fails and names `factory register`. Following a link to an item the choice does not show chooses its repo (or Global, or All); `Backspace` brings the earlier choice back.

**Which boards and stores it reads.** The workspace's board and `openspec/`, and for each registered repo, by footprint:

| Footprint | Tasks and decisions | Changes and specs |
|---|---|---|
| `none` | The board in `targets/<repo>/`, and the workspace's | `targets/<repo>/` |
| `specs` | The board in `targets/<repo>/`, and the workspace's | The repo's checkout |
| `full` | The workspace's board and the board in the repo's checkout | The repo's checkout |

A repo's checkout is the one you run the view in when that is the repo's (a worktree too), else the one recorded on this machine. Its items have the repo's name after the ID (`TASK-1 (pilot)`), since two boards can have the same ID. Links, text, updates and badges for other worktrees and branches come from the item's own board. The first screen shows what is in the workspace; what is in the repos' checkouts comes in as soon as it is read, and stays live as the workspace's does. When a repo has no recorded checkout, or its board cannot be read, choosing it says so in the status line with what to do; the other repos still show.

The specs list also holds the specs an active change adds, with the status `proposed`: their text is the change's delta, so new specs can be read there before the change is archived.

Columns are as wide as their longest value. When a row does not fit, the widest columns are cut first, with `…` (an ID or name keeps at least 24 characters), and the title runs to the edge; a wider terminal, or the list-only mode, shows more.

`v` switches to a list-only mode: the list takes the full width, and `Enter` opens the selected item in a popup with the same heading, links and text. `factory view --list` starts in it. The view starts with two panes otherwise, and does not remember the mode. In the popup, following a link shows the linked item there, `Backspace` goes back, and `Esc` closes the popup on the item it last showed. `e` and `g` work on that item; a key that changes the list (`1` to `9`, `t`, `R`, `/`, `s`, `o` and the like) closes the popup first.

The task list starts without done tasks, those with the last status in the board's `statuses`; the top bar shows `status not Done`. Every other list, and `0` (all), starts with every status shown. `s` picks the statuses to show and `S` shows them all. The choice lasts until you quit. Following a link to a done task shows done tasks in the list; `Backspace` or `c` hides them again.

On a narrow terminal the top bar and the key legend wrap onto more rows.

| Key | Does |
|---|---|
| `↑` `↓`, `PgUp` `PgDn`, `Home` `End` | Move in the focused list (it stops at the ends), or scroll the text (`Space` pages too) |
| `v` | Switch between two panes and the list alone |
| `Enter` | On an item: move to its links (or its text if it has none); in list-only mode, open its popup. On a link: select that item, switching kind and repo, showing its status and clearing the filter if they hide it. On a reference or groma element link: show its text in the text pane |
| `Backspace` | Back to the item before the last jump, or to the item's own text after a reference or element was shown |
| `Tab`, `Shift+Tab` | Move between the list and the links, and the text when it is longer than its pane |
| `1` to `9`, `0` | List tasks, decisions, changes, specs, ideas, questions, research, retrospectives or notices; `0` lists all. Each keeps its own filter and sort |
| `R` | Choose All, Global or a repo: a popup with the open tasks of each. `Enter` applies, `Esc` leaves the choice as it was |
| `[` / `]` | Previous or next choice of All, Global and the repos, around at the ends |
| `s` | Choose the statuses to show: a popup with a checkbox per status of the list (the board's order for tasks). `Space` or a click checks one, `Enter` applies, `Esc` leaves the list as it was |
| `S` | Show every status; again, hide those the list starts without |
| `l` | Choose the labels to show, for tasks: a popup with a checkbox per label. Tasks with any of the checked labels are listed; none checked is any label. `Space` or a click checks one, `c` clears them all, `Enter` applies, `Esc` leaves the list as it was |
| `L` | Remove the label filter |
| `t` / `T` | Next or previous list. It also reaches the lists with no number: repos, systems, interfaces and any other doc type |
| `c` | Put the list back as it starts: no filter or label, done tasks hidden again, board order |
| `o` / `O` | Change the sort (board order, ID, status, title, and for tasks priority and last updated, newest first) / reverse it. Ties sort by ID, ascending even when reversed |
| `/` | Edit the filter (only `/` or a mouse click moves there); `Enter` keeps it and returns to the list, `Esc` clears it and returns |
| `e` | Update the selected item, or the groma element selected in the links (see below) |
| `g` | Open groma's own terminal map of the selected groma element's repo (or the selected item's repo, or the chosen repo, or the workspace's own map); quit it with Ctrl+C to come back to the same item and link, read again. It opens on the whole map: find the element there. With no map or no groma, the status line says so |
| `r` | Read the workspace again (the view also does this on its own, see below) |
| `q` | Quit |
| `Esc` | Close the popup; with none open, ask before quitting: `Enter`, `Esc` or `y` quits, any other key stays |

The view reads the workspace again on its own when its files change: an edit from another session, an editor or a `git checkout` shows up within a second, and the selection, link and scroll stay where they can. It uses the OS's file notifications, not polling, on `backlog/`, `knowledge/` and each store's `openspec/` and groma map, other worktrees' `backlog/` and the board repo's branch refs, and on the same folders in the checkouts of repos at `specs` and `full`; nothing else in a target repo is watched. If the OS runs out of watches, `r` still works.

The view also shows tasks from other worktrees and branches of the repo that holds the board (the product repo at footprint `full`, the workspace repo at `none` and `specs`). It reads each other worktree's files, uncommitted edits included, and each local or already fetched branch not yet merged into your checkout; it never fetches. Only the task files a worktree or branch changed since it split from your checkout count, so an old branch does not show old states. When a task's status there differs from yours, a badge after its status says so (`wa: Done`, where `wa` is the worktree's folder or the branch's name). A task that exists only elsewhere is listed with its status there and an `only` badge; it has no updates, since it is not on your board, and its text comes from its file. A branch or worktree whose name holds a task's ID (`build/task-65-view`), here or in a target repo, shows as a badge on that task with no status; nothing depends on that naming. The detail pane lists each place in full. `factory next` and `factory links` still read only your checkout's board. A worktree added while the view is open shows on the next read; edits in it are watched from the next start. What collides when you work in parallel, and opt-in ways around it, are in [workflow.md](workflow.md) §10.

Each type of knowledge doc has its own list. The top bar always shows the lists with a number key, even when empty, and any other type's when the workspace has docs of that type. The rows leave out the doc's folder and show the type's columns, and a doc's heading shows its description and the facts of its type that have a value. The columns and facts:

| Type | Columns | Heading |
|---|---|---|
| idea | priority, stage | priority, stage, change |
| question | priority | priority, stage, answer |
| research | `until` its `stale_after` date | `stale_after`, `superseded_by` |
| retrospective | findings, findings without a follow-up | the same counts, stage |
| repo | footprint | footprint, store, resource, AI disclosure |
| system | none | resource, team, domain |
| interface | kind, version | owner, consumers, kind, version, resource |
| any other | none | stage |

A research note past its `stale_after` shows the date in love, unless it is deprecated. Notices are listed on their own (`6`), not among the docs.

The filter matches words, in any case, in an item's ID, title or status, plus `status:` and `label:` terms. Words search only the statuses shown: press `S` to search done tasks too. A `status:` term takes over from the statuses picked with `s`, so `status:done` lists done tasks though they are hidden (the top bar then shows `status as typed`). Quote a phrase to keep its words together: `"to do"`, `status:"in progress"`. Status ignores spaces and case (`status:todo` and `status: ToDo` match "To Do"), a leading `-` excludes (`-status:done`), and repeating a key matches any of its values (`status:todo status:progress`). For example, `label:cli status:todo` lists CLI tasks not started yet.

Links to tasks that are not on the board are shown but cannot be followed. A reference to a file in the workspace shows that file in the text pane (markdown rendered, any other text in a code block); a URL, folder, binary or missing file, or a path outside the workspace shows a short note.

`e` opens the updates for the selected item. Each one runs the owning tool's command, and the list is read again after; the view never edits a tool's files.

| Item | Updates | Runs |
|---|---|---|
| Task | Set status, add a label, remove a label, assign, set priority, comment | `backlog task edit <id>` with `-s`, `--add-label`, `--remove-label`, `-a`, `--priority` or `--comment` |
| Task | Archive as wontfix, after a confirmation that names the open tasks it still blocks | `backlog task edit <id> --add-label wontfix`, then `backlog task archive <id>` |
| Active change | Validate (read-only) | `openspec validate <name> --type change`, in the change's store |
| Active change | Archive: shown, not run, because `factory tasks-md` comes first (workflow §2.6) | Shows `factory tasks-md <name>`, `openspec archive <name>` and `factory relink <name>` to run yourself |
| Notice | Activate or deactivate. Activating one that has ended is refused, and the view shows why | `factory notices activate\|deactivate <id>` |
| groma element (selected in the links) | Add a tag | `groma edit <id> --add-tags <tag>`, in the element's store |

Assign takes names separated by commas or spaces, adds the `@` Backlog.md expects, and clears the assignees when left empty. If a command fails, the view shows its error and changes nothing else: when archiving fails, the `wontfix` label it just added is removed again. Decisions, specs, docs, title, description and dependencies are not updated from the view: use their tool or an editor; the detail pane shows the command that opens the item (`open:`).

## 7. Keep research current

A research note in `knowledge/research/` is `draft` until something relies on it, `stable` once it is relied on, and `deprecated` once replaced. The rules are in [conventions.md](conventions.md) §4.1. You change the status by hand; `factory index` tells you when it looks wrong, reading which decisions and tasks cite each note:

```text
  warn  research: knowledge/research/x.md: looks stable: every decision citing it is accepted (decision-3); set status: stable
  warn  research: knowledge/research/y.md: past stale_after (2027-03-10): re-check its findings, then move the date or deprecate it
  warn  research: knowledge/research/z.md: deprecated with no superseded_by: its replacement research is not done yet
```

These are warnings: `factory index --check` still passes. In a workspace, `factory next` ends with a count of them (`Research notes: 3 status warning(s)`) so they are seen at the start of a session. To mark a note replaced, set `status: deprecated` and `superseded_by: <new-note>.md`.

### Look back on a session

At the end of a session worth learning from, type `/factory-retro` or ask "what could be improved in this session?". It never starts on its own. The agent goes back over the session, shows you what was missing and proposes a follow-up for each finding: a task, a decision or no action. It creates only what you agree to, and writes the result to `knowledge/retros/<date>-<topic>.md`. It also offers to move what the agent saved to its own memory into the workspace's files, where your other machines and teammates can see it. Run it in the session itself: a new one has no transcript to look back on.

`factory index` fails when a finding has no follow-up, or when a follow-up names a task or decision that does not exist. It warns when a retrospective still `open` has them all:

```text
  FAIL  knowledge/retros/2026-12-17-x.md: finding F3 has no follow-up
  FAIL  knowledge/retros/2026-12-17-x.md: F1's follow-up TASK-999 names nothing in the workspace
  warn  retrospective: knowledge/retros/2026-12-17-x.md: looks closed: every finding has a follow-up; set status: closed
```

## 8. Upgrade a workspace

A workspace keeps the text its templates had when it was made: the workspace `CLAUDE.md`, and the tracker, triage-label, domain and standards docs in `targets/<repo>/agents/` for each repo at footprint `none`. To bring them up to a newer toolkit:

1. Commit or stash your changes in the workspace. Refresh never touches a file with uncommitted changes, so anything it replaces stays in git.
2. Set `toolkit:` in `factory.yml` to the new version, then run any `factory` command, such as `factory doctor`: if that version is not installed yet, the launcher prints the two commands that install it. Run `factory adapter claude-code` or `factory adapter copilot` again too: the hooks there follow on their own, but the skills are registered from one release's folder, and a hook that is new in a release, such as the list of repos, is only added then. `factory doctor` warns when one is missing.
3. Run `factory refresh --check` to list the files behind the templates, then `factory refresh` to update them.

   In a workspace from before each repo had a board of its own, `factory refresh` also makes those boards, each with its default short, and has the repo docs name them. New tasks go there. The workspace's own board keeps its prefix and its tasks: finish the open ones where they are (`factory index` lists them), as no command can change a task's prefix. When a short is taken, refresh names the repo and goes on; choose one with `factory register <path> --prefix <short>`, then refresh again. The skills' config of a repo at `specs` is in the repo, where refresh does not write: `docs/agents/domain.md` there still names the workspace's board for decisions until you change it.

For each file that differs, refresh shows a diff of what it would write and asks. Your own edits (a rule you added to `CLAUDE.md`, the team's labels in `triage-labels.md`) are merged with the new template against the last render, which `init`, `register` and `refresh` record in `.factory/rendered`. A clean merge keeps them. When your edit and the template change the same lines, applying writes conflict markers (`<<<<<<< yours`) for you to resolve. A file with no recorded render, such as one in a workspace made before this command existed, cannot be merged: its diff shows your lines as removed (`-`), and you decide.

`--yes` applies only what is safe (new files, files you never edited, clean merges) and leaves the rest for you. `--check` changes nothing and exits non-zero while a file is behind, for CI. Glossaries and `factory.yml` are yours and never refreshed, and neither are the factory files in a product repo at footprint `specs` or `full`: those go through the team's review.

> [!question] Guess
> The agents/ docs hold the workspace's absolute path from the machine that rendered them, so a teammate's refresh rewrites those lines with theirs. The workspace `CLAUDE.md` holds none: it names toolkit files through `factory path`.

### Remove old releases

Each toolkit release takes about 300 MB, and an upgrade leaves the old one in place. To see what is installed and what uses it:

```sh
factory releases            # changes nothing
factory releases --remove   # asks about each unused release
```

```text
Toolkit releases in /home/you/.local/share/factory
  0.6.0        301 MB  in use
             the newest, which the launcher runs outside a workspace
  0.5.0        300 MB  in use
             workspace /home/you/source/repos/my-factory
  0.4.0        299 MB  unused
```

`--remove` needs a terminal, asks about one release at a time and deletes only those you answer `y` to. It never offers a release that a workspace on this machine names, that runs now, that is on this shell's `PATH`, that the launcher runs, or that your Claude Code or Copilot CLI settings name (run the adapter command again to move those to the current release). Your store clones in `stores/` and anything else that is not a release are left alone.

When a listed workspace or your AI tool's settings cannot be read, it removes nothing, since any release may be in use. It names the problem: for a workspace you deleted, remove its line from `~/.config/factory/workspaces`. If another shell's profile still names a release's folder (`.../0.4.0/bin/factory env`), change that line to `eval "$(factory env)"` first: only the `PATH` of the shell you are in is checked. To get a removed release back, install it again (step 1).

> [!note] Which release
> `factory releases` needs toolkit 0.6.0 or newer on Linux, and 0.7.0 or newer on macOS and Windows.

## What works today

| Step | Today | Planned |
|---|---|---|
| Install | `bootstrap.sh` (Linux, macOS), `bootstrap.ps1` (Windows), `factory install`, `factory doctor`, `factory adapter claude-code`, `factory adapter copilot`; the launcher on every OS | |
| Workspace | `factory init`, machine list, default workspace, `factory refresh` | `factory upgrade` (one command for the version bump) |
| Remove old releases | `factory releases`, `factory releases --remove` | |
| Register a repo | `factory register`, any footprint, with `--no-map` to leave out the map; `--all <folder>` to pick from a folder of repos; `/factory-register` asks about team, workspace and footprint first | |
| Move a repo to another footprint | `factory footprint <repo> <none\|specs\|full>`, between any two; into the repo, run again after the merge; `/factory-footprint` asks for the team's agreement first | |
| Use the team's issue tracker | `factory register --tracker github`: the tracker doc; `factory issue <url>` reads an issue or pull request live | Azure DevOps, Jira, GitLab (TASK-75 to TASK-77) |
| Map a repo | `factory register` and `factory map` set up, pin and rescan its groma map; `factory index` warns about a missing or off-pin map, or one that should show tasks and does not; `g` in `factory view` opens groma's map | A map browser inside the view (waits for a groma JSON output) |
| See a team or org's systems | `/factory-landscape` rebuilds `architecture/` from the registered repos' maps | Reading team workspaces' landscapes from an org workspace |
| Start a session | From any folder, with the adapter's session hooks and guard | Live check in an interactive session (TASK-5) |
| Model tiers | `tiers:` in `factory.yml`, applied by `factory adapter claude-code` | Skills that ask for a tier, once measured; Codex's models (TASK-85) |
| Temporary instructions | `factory notices` (`list`, `add`, `activate`, `deactivate`, `rm`), loaded at session start; shown in `factory links` and `factory view` | |
| Flow | `/factory`, `/factory-grill`, `/factory-promote`, `/factory-slice`, `factory-glossary`, `/factory-retro`; upstream skills for the rest | |
| Say how you test, release and operate | `playbook.md` per repo or for the workspace, by hand or with `/factory-playbook` | Flows drawn from real playbooks |
| See what to work on | `factory next`, run in a workspace, a registered repo (that repo's work, and how many tasks are ready in other repos or global; `--all` lists the whole workspace's) or outside any repo (the workspace of the repos below, else the default one): tasks in progress, ready tasks by priority, changes to archive or slice; `--label <label>` narrows it, `--limit <n>` caps the ready tasks | |
| Get a task's context from any folder | `factory work <task>`: its repo, checkout, where its files are and the notices in force (§4) | |
| See how items link | `factory links` (tasks, decisions and their Related lists, changes with archived ones' specs, specs, docs, groma elements), `factory view` (TUI, with task, change and groma tag updates through the owning tools) | Tracker issue updates (needs a bridge) |
| See what a session cost | `factory usage` (Claude Code and Copilot CLI sessions; [usage-report.md](usage-report.md)) | Other AI tools: an adapter writing the same rows |
| See how sessions start: context, first calls, docs read | `factory usage --starts` (Claude Code sessions; [usage-report.md](usage-report.md) §1.2) | Other AI tools, Copilot CLI included: an adapter writing the same rows |
| Check the factory still works | `node tools/bench/continue/run.mjs`, and `node tools/bench/compare.mjs` to compare toolkit versions ([benchmarks.md](benchmarks.md)) | |
