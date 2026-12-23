---
type: convention
title: Distribution
description: How the factory is installed, pinned, checked and upgraded, and how adapters make it run on each AI tool.
status: draft
tags: [distribution, install, adapters, doctor]
---

# Distribution

The factory is a distribution, much like a Linux distribution: it ships its own skills for every step of its flow, plus a pinned set of upstream tools it installs and uses as they are.

## 1. What it pins

The lockfile, [`factory.lock.yml`](../factory.lock.yml) at the toolkit root, holds the toolkit version, the minimum Node version, and every dependency at an exact version. The factory CLI reads it as YAML. The bootstrap script (with Node) and the release workflow (with sed) read its `toolkit` line and `binaries` section line by line, so those two keep their present shape.

| Dependency | Pinned by | Required |
|---|---|---|
| Matt Pocock skills | commit sha | yes |
| Backlog.md CLI | npm version | yes |
| OpenSpec CLI | npm version | yes |
| groma.md CLI | npm version | optional until its trial passes |
| groma scanners | npm version, one per scanner | only those a repo's map uses |
| factory CLI binary | sha256, one per platform | yes |

Node (22.20 or newer, for OpenSpec 2.3.0), npm and git are the only prerequisites for using a release. Node is required only because Backlog.md and OpenSpec are npm packages. The Pocock skills are pinned as a source ([decision-17](../backlog/decisions/decision-17%20-%20The-factory-owns-the-skills-that-carry-its-flow-forking-upstream-where-one-fits-skills-use-the-CLI-first-and-may-write-freeform.md)). Where one fits a step of the factory's flow, the factory forks it into a `factory-<verb>` skill that knows the flow, with a provenance note (upstream skill, pinned commit, MIT notice), and the install leaves the upstream original out. The others are used unmodified, configured through their own config files. On a pin bump, upstream's diff for each forked skill is read and what helps is taken (§1.3).

**Forks.** Each skills repo in the lockfile has a `forks:` list: the names of its skills the factory has forked. The adapters leave each listed skill out; in Claude Code that is a permission deny rule (§5). A fork's folder (`skills/factory-<verb>/`) holds a `PROVENANCE.md` naming the upstream repo and skill, the upstream commit last reviewed, and upstream's licence notice (MIT for the Pocock skills). It sits beside `SKILL.md`, not in it, so it costs no tokens when the skill loads. Adding a fork means three changes together: the factory skill, its `PROVENANCE.md`, and the upstream name in `forks:`.

> [!question] Guess
> That the provenance note is a separate `PROVENANCE.md` in the fork's folder, rather than a section of `SKILL.md`. Chosen in TASK-133 to keep it out of the loaded skill.

groma reads code only through scanner plugins, which it installs per repo map from npm. The lockfile's `scanners` section pins every official scanner at a version compatible with the pinned groma (`status` is groma's own: `available` or `experimental`). To add one to a map, run `groma plugin add <npm>@<version>` with the lockfile's values, never a bare package name; `groma scanner discover` says which a repo needs. groma downloads and caches the scanner itself, so `factory install` does not install them. Bumping groma means checking each scanner's `groma.scanner.discovery.compatibility` (`npm view <npm>@<version> groma`) and bumping the scanners with it. Arduino `.ino` sketches are read by no scanner.

### 1.1 The factory binaries

The factory CLI ships as a native binary per platform ([decision-6](../backlog/decisions/decision-6%20-%20The-factory-CLI-moves-from-shell-to-C-native-AOT-command-by-command.md)). Users need no runtime for it: on Linux it needs only glibc. The lockfile's `binaries` section has one item per platform:

| Field | Meaning |
|---|---|
| `platform` | `linux-x64`, `linux-arm64`, `osx-x64`, `osx-arm64`, `win-x64` or `win-arm64` |
| `url` | where the release hosts that binary |
| `sha256` | the binary's hash; install refuses a download that does not match |

Supported platforms:

- **Linux:** glibc 2.28 or newer, for example Debian 10, Ubuntu 20.04 or RHEL 8 (and its rebuilds). Node 22's own binaries already need glibc 2.28, so the binary adds no new floor. Release builds run in AlmaLinux 8 and fail if the binary needs a newer glibc. musl distributions such as Alpine are not supported, as with Node's official builds.
- **macOS** and **Windows:** x64 and arm64, on the versions .NET 11 supports.

> [!question] Guess
> The macOS and Windows minimums follow .NET 11's support policy; they are not tested on old versions.

### 1.2 Releasing

A release is cut by hand with the `release` workflow ([`.github/workflows/release.yml`](../.github/workflows/release.yml)), given a version such as `0.2.0`:

1. Each platform builds on its own runner, since native AOT does not cross-compile across operating systems. Each build runs the tests, publishes the binary and runs the tests again against it where it can run (`win-arm64` is built on x64 and not run). Linux builds also check the glibc floor. macOS and Windows x64 builds also install the new binary with their bootstrap, from a local server and into a throwaway home, and run `doctor` (`try-bootstrap.sh`). The scripts are in `tools/factory/release/`.
2. With `dry_run` off, a last job writes the version and each binary's `url` and `sha256` into `factory.lock.yml`, commits that to `main`, tags it `v<version>`, and creates the release with the binaries and a `SHA256SUMS` file attached.

A release needs all six platforms: when a runner is unavailable, run the workflow again later. Releases up to 0.6.0 have Linux binaries only; 0.7.0 is the first with all six.

**Which workflow tests what:**

| Workflow | When | Runs |
|---|---|---|
| `ci` | every push, any branch | Linux x64: `dotnet test`, then the AOT publish and `dotnet test` against it (`FACTORY_BIN`), then `node --test` on `tools/bench` |
| `ci-other-os` | pushes that change `tools/factory/`, and weekly (Mondays) | macOS and Windows: `dotnet test`, and `node --test` on `tools/bench` |
| `speed` | pushes that change `tools/factory/Factory.Cli/` or the speed bench, and by hand; nobody waits for it | Linux x64: times the CLI against a fixed reference version and fails when a command is clearly slower ([benchmarks.md](benchmarks.md) §5) |
| `bootstrap` | pushes to `main` that change the bootstrap, checkout shim, npm pins or lockfile | a fresh Linux machine (x64 and arm64) installs the published release with only node, npm and git; macOS (arm64 and x64) and Windows x64 runners install it too, once the lockfile lists their binaries |
| `release` | by hand | each platform's build: tests, AOT publish, tests against the binary, glibc floor (Linux), bootstrap and `doctor` (macOS, Windows x64) |

A failure shows as a red check on the commit. None of them runs agent sessions (benchmarks cost money; [benchmarks.md](benchmarks.md)).

The binaries are built from the commit just before the release commit. The release commit changes only the lockfile, which the binary reads at run time rather than building in, so the two match.

### 1.3 Bumping a skills pin

A bump of a skills repo's `tag` and `sha` in the lockfile includes a review of each skill under its `forks:`. It is a review, not a sync ([decision-17](../backlog/decisions/decision-17%20-%20The-factory-owns-the-skills-that-carry-its-flow-forking-upstream-where-one-fits-skills-use-the-CLI-first-and-may-write-freeform.md)): take what helps the fork, leave the rest.

1. In a clone of the upstream repo, for each fork, read its diff from the commit its `PROVENANCE.md` names (**Last reviewed against**) to the new pin, at the folder the note gives:

   ```sh
   git diff <last reviewed sha> <new sha> -- skills/engineering/to-tickets
   ```

   An empty diff may mean the skill moved: check that the folder still exists at the new commit, and correct the note's path if not.
2. Carry over what helps, in the fork's own words, following [conventions.md](conventions.md) §7.
3. Set **Last reviewed against** to the new commit in every fork's `PROVENANCE.md`, including those with no diff, and update its licence notice if upstream's changed.
4. Check that each name under `forks:` still exists upstream, since a deny rule for a renamed skill matches nothing. Read the changelog for new skills that fit a step the factory wrote itself.
5. Commit the pin, the forks and their notes together. `git grep -L <new sha> -- 'skills/*/PROVENANCE.md'` then prints nothing: it lists the forks not yet reviewed.

Skills the factory uses unmodified need no diff review, but `factory-grill` calls `grilling` by name: check it still exists.

## 2. Install

- One install command per adapter. The shared part is the factory CLI, which reads the lockfile; each adapter adds its own steps (for example, installing the skills into that AI tool).
- Pinned tools go into a **factory-managed folder per user**, one per toolkit release, never `npm i -g`. Two workspaces on different toolkit versions can coexist, and versions the user installed themselves are untouched. Global installs are opt-in.
- The shared part is the factory CLI, a native binary that runs every command ([decision-6](../backlog/decisions/decision-6%20-%20The-factory-CLI-moves-from-shell-to-C-native-AOT-command-by-command.md)). A release's `bin/factory` is that binary. In a toolkit checkout, [`tools/factory/factory`](../tools/factory/factory) is a small shim that picks the build to run: the local `dotnet publish` (refused when older than its sources, except for `env` and `version`, so a stale build still gets its PATH), else the installed release's binary.
- Install has two stages. [`tools/factory/bootstrap.sh`](../tools/factory/bootstrap.sh) picks the machine's platform, downloads the binary the lockfile's `binaries` section names (with curl, wget, or else Node), and refuses it unless its sha256 matches. It then runs `factory install` with that binary, which copies it into the release. On Windows, [`bootstrap.ps1`](../tools/factory/bootstrap.ps1) does the same in PowerShell. Run it from a checkout of the toolkit at a release tag:

  ```sh
  git clone --depth 1 --branch v<version> https://github.com/Retucex/AISoftwareFactory factory-toolkit
  sh factory-toolkit/tools/factory/bootstrap.sh     # --skip-optional leaves groma off PATH
  eval "$(~/.local/bin/factory env)"                # macOS: ~/.local/share/factory/<version>/bin/factory
  factory doctor
  factory adapter claude-code    # the adapter step, per AI tool (§5): claude-code or copilot
  ```

  ```powershell
  powershell -ExecutionPolicy Bypass -File factory-toolkit\tools\factory\bootstrap.ps1
  & "$HOME\.local\share\factory\<version>\bin\factory.cmd" env --shell pwsh | Invoke-Expression
  ```

  The platforms are those of §1.1. On an Apple silicon Mac the bootstrap picks arm64 also in a shell that runs under Rosetta; on Windows it reads the CPU from the registry for the same reason. The `bootstrap` workflow checks the published release (§1.2).
- **A local build stands in** for the download in a checkout with the .NET SDK: `dotnet publish tools/factory/Factory.Cli`, then `tools/factory/factory install`. A binary whose sha256 is not the lockfile's is marked as a local build in the release, and `doctor` warns about it instead of failing.

- A release folder is `${XDG_DATA_HOME:-~/.local/share}/factory/<toolkit version>/` (override with `FACTORY_HOME`):

  ```text
  <version>/
    bin/        factory, backlog, openspec, groma (links; on Windows, `.cmd` files that forward)
    npm/        the pinned npm packages
    skills/     each skills repo, checked out at its pinned sha
    toolkit/    a copy of the lockfile, the factory script and binary, docs/, templates/,
                skills/ (the factory skills) and GLOSSARY.md, so the release keeps working when the toolkit
                checkout moves on; `factory path` prints where a file here is
  ```

- Running `install` again skips what is already at its pin. Running the bootstrap again replaces the release's binary with a checked download. `factory env` prints the lines that put a release's `bin/` on `PATH` (for a shell profile or direnv); `factory env --shell pwsh` prints them for PowerShell.
- **The launcher** ([decision-18](../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md)) is a small script `install` writes to `~/.local/bin/factory` on Linux and macOS (its source is [`launcher.sh`](../tools/factory/Factory.Cli/launcher.sh)). On Windows it is a copy of the release's binary, `~/.local/bin/factory.exe`, which acts as the launcher when it runs from there and runs the release it picks as a child ([decision-22](../backlog/decisions/decision-22%20-%20On-Windows-the-launcher-is-a-copy-of-the-factory-binary-and-hooks-run-it-with-no-shell.md)). It runs the release the nearest `factory.yml` names, else the newest installed, and prints how to install a named release that is missing. It covers `factory` only, so it shadows no tool you installed yourself. For `factory hook` it always runs the newest release, since the hooks serve every repo on the machine. The number on its second line is its version (in the Windows copy, the string `factory-launcher-exe:<n>;`): `install` and `doctor` replace an older launcher, leave a newer one, and never touch another program or a link at that path. On Windows the adapters write hooks that need no POSIX shell: Claude Code's exec form (the program in `command`, its arguments in `args`) and Copilot CLI's `powershell` command.
- **Nothing rendered names a release's folder.** The workspace `CLAUDE.md` names the toolkit's files through `factory path <file>`, and the hooks run the launcher, so an upgrade changes neither. The skill marketplaces still point into one release (§5).
- **Old releases stay until a person removes them.** `factory releases` lists the installed releases with their size and what uses each; `--remove` asks, in a terminal, before deleting each unused one. The rules for "in use" are in the [`releases` spec](../openspec/specs/releases/spec.md). How to run it: [user-guide.md](user-guide.md) §8.

The npm tools' own dependencies are locked too: the toolkit ships [`tools/factory/npm/`](../tools/factory/npm/) (`package.json` with the lockfile's pins, optional tools as `optionalDependencies`, and its `package-lock.json`), and `install` runs `npm ci` from it. `--skip-optional` leaves the optional tools off PATH but still installs them: npm's `--omit=optional` would also drop the required tools' own optional dependencies, such as backlog.md's platform binary. A test checks that `package.json` and `package-lock.json` pin what `factory.lock.yml` does. To bump an npm pin, change it in `factory.lock.yml` and `tools/factory/npm/package.json`, then run `npm install --package-lock-only --prefix tools/factory/npm`.

## 3. `doctor`

`doctor` checks the machine against the workspace's `factory.yml` (found in the current folder or above it, or given with `--workspace`):

- reports anything missing or out of date and offers to fix it; it never installs globally;
- registers every OpenSpec store the workspace lists (registration is per machine);
- checks that the release's factory binary has the lockfile's sha256 for this platform, and fails if it does not (a local build only warns);
- runs each pinned tool (`<tool> --version`) and fails when one is installed at the right version but does not run, as when a platform binary was left out;
- reports groma as missing without failing;
- checks that the launcher is there and current, offering to write it, and that `~/.local/bin` is on `PATH`; these only warn;
- once an adapter is set up, fails when the hooks run a file that does not exist, and warns when they name a release although the launcher is there, or when a hook this release's adapter writes is not in the settings, naming the `factory adapter` command that adds it;
- once `factory adapter claude-code` has been run (its hooks or the `factory` marketplace are in the settings): fails when the factory skills are missing from the release or registered from another release's folder, or when a fork the lockfile lists has no deny rule, naming the fix (`factory install`, `factory adapter claude-code`); and names an upstream skills plugin also installed from another marketplace (such as `mattpocock-skills@claude-plugins-official`) as information only, never removing it or offering to;
- once `factory adapter copilot` has been run: fails when the skills its settings list are not exactly this release's, naming the fix;
- warns when a factory skill or subagent in the release does not have the model its tier maps to ([conventions.md](conventions.md) §4.4), as after a reinstall or an edit to `tiers:`, and fails when `tiers:` in the default workspace's `factory.yml` cannot be used;
- stops with a clear message when the workspace asks for another toolkit version.

It asks before each fix. `--yes` fixes without asking (except cloning a referenced store, below), `--check` only reports (for CI), and without a terminal it only reports. It exits non-zero while a problem remains.

`factory.yml` in the workspace root:

```yaml
kind: team              # personal, team or org
toolkit: 0.1.1          # toolkit release this workspace uses
tiers:                  # optional: other models for the model tiers, per AI tool (conventions.md §4.4)
  claude-code:
    fast: sonnet
stores:                 # OpenSpec stores to register on each machine
  - id: platform
    path: .                       # a team or org workspace's own store
  - id: billing-api
    path: targets/billing-api     # relative to the workspace, or absolute
  - id: acme-platform             # another workspace's store, read-only context
    git: git@host:org/platform-workspace.git
    ref: v2                       # optional; the remote's default branch when left out
```

A store with `git:` and no `path:` is a **referenced store** ([decision-14](../backlog/decisions/decision-14%20-%20A-referenced-store-is-a-git-URL-OpenSpecs-registry-holds-its-local-path-and-doctor-clones-it-when-missing.md)). Its local path is the folder OpenSpec has registered for its id (`openspec store list`), so each teammate keeps their clone where they like. `doctor` accepts it when that folder exists and its `origin` is the same repo as the `git:` URL (the SSH and HTTPS forms are the same).

**A clone of another repo fails** ([decision-19](../backlog/decisions/decision-19%20-%20A-store-id-registered-to-a-clone-of-another-repo-fails-doctor-and-a-workspace-cannot-give-a-store-a-local-alias.md)): OpenSpec registers one clone per id on a machine, so two workspaces that give one id to different repos would read each other's specs. `doctor` names both URLs and the fixes. Give a store an id that names its organisation (`acme-platform`, not `org-platform`) to avoid the clash. A fork is another repo: list the fork's URL in `git:`.

**Cloning needs a person's yes** ([decision-20](../backlog/decisions/decision-20%20-%20Doctor-clones-a-referenced-store-only-when-a-person-agrees-to-that-clone-and-check-contacts-no-remote.md)), since it uses the machine's git credentials. When the id is not registered, `doctor` in a terminal asks whether to clone the URL into `stores/<id>` under the factory data folder, at `ref:` when given, and registers the clone. Declined, under `--yes` or `--check`, or with no terminal, it clones nothing and names both fixes: that clone, or registering a clone you already have (`openspec store register <folder> --id <id>`).

For each registered `git:` store, `doctor` fetches the clone and warns when it is behind its ref (`ref:`, else the remote's default branch), naming the count. It never pulls, checks out or otherwise changes a clone after cloning it: you pull when you are ready. A failed fetch (offline) is a warning too. `--check` skips the fetch, so it contacts no store's remote.

The stores folder sits next to the release folders under the factory data folder (`FACTORY_HOME`, else `XDG_DATA_HOME/factory`, else `~/.local/share/factory`). [decision-18](../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md) settles what the factory keeps on a machine.

`factory index` checks a workspace's knowledge docs and rebuilds `knowledge/index.md`; the rules it applies are in [conventions.md](conventions.md) §4.

## 4. Upgrades

Upgrading means bumping the toolkit version in a workspace's `factory.yml`. When that version is not installed, the launcher prints the commands that install it; `doctor` stops while the workspace asks for another version than its own (§3). Each release's notes list any migration the workspace needs. A workspace never upgrades silently.

`factory refresh` then brings the files the factory rendered into the workspace up to the new templates: the workspace `CLAUDE.md` and the `targets/<repo>/agents/` docs of repos at footprint `none`. It refuses to run when `factory.yml` names another toolkit version than its own. `init`, `register` and `refresh` record the git blob of each file's last render in `.factory/rendered`; refresh merges the owner's edits three ways against it (`git merge-file`), shows a diff before each change and asks. It never touches a file with uncommitted changes, so whatever it replaces is still in git. How to run it: [user-guide.md](user-guide.md) §8.

## 5. Adapters and the session context

Skills read their config through a pointer in the agent's context, never through files in the product repo. Each adapter says how its AI tool gets that pointer.

**Claude Code** ([decision-5](../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md), research in [session-start-folder.md](../knowledge/research/session-start-folder.md)): sessions start wherever the person works. `factory adapter claude-code` ([adapters/claude-code](../adapters/claude-code/README.md)) writes, once per machine and at user level:

- the factory skills: the release's `toolkit/skills/`, as the `directory` marketplace `factory` with its one plugin `factory` enabled. They carry the toolkit's version, with no pin of their own;
- the pinned skills: each skills repo in the release that is a Claude Code plugin marketplace, as a `directory` marketplace with its plugins enabled;
- a `permissions.deny` rule `Skill(<plugin>:<skill>)` for each upstream skill the lockfile lists under `forks:` (§1), so the model never loads a forked original. It matches by name, so it also covers the same plugin installed outside the factory. The original stays in the model's skill list but is refused; checked with Claude Code 2.1.352, where a fork with the same description beside a denied original was picked 3 times in 3;
- the model of each tier ([decision-13](../backlog/decisions/decision-13%20-%20Factory-text-asks-for-a-model-tier-never-a-model-each-adapter-maps-tiers-to-models.md), [conventions.md](conventions.md) §4.4), into the release's copy of the factory skills and subagents, not the settings: a `model` line under `tier`, only where the work runs in a subagent. Claude Code loads the skills from that folder in place and reads them again at each session start, so nothing is reinstalled;
- a `SessionStart` hook that matches the repo's `origin` URL against the `resource:` key of each workspace's `knowledge/repos/` docs (a repo with no `origin`, or a worktree of it, is matched by the checkout recorded on this machine; after a move, `factory register <path> --name <repo>` records it again), and prints that workspace's `CLAUDE.md`, the repo doc path and, at footprint `none`, the rule that no factory files go in the repo. When all that is over 10,000 characters, it prints the rest and, in place of the `CLAUDE.md` text, its path and an instruction to read the whole file first: Claude Code would replace the output with a file path and a short preview, and not ask the model to read the file. The `CLAUDE.md` that `factory init` writes fits, with room for rules of your own. Outside any repo and any workspace it depends on the folder ([decision-23](../backlog/decisions/decision-23%20-%20Outside-any-repo-a-command-or-session-works-in-the-workspace-its-folder-resolves-to-and-may-write-there.md)): with registered repos checked out below it, the hook prints the path and the `CLAUDE.md` of the workspace they resolve to, within the same limit; anywhere else, the home folder included, a pointer: each listed workspace with its repos and its `factory next` command, and what to run and read before working on one, with no instructions;
- a second `SessionStart` hook, `factory hook repos`, that says where the repos are: in a folder outside any repo that holds registered repos, each repo of the workspace it resolves to with its footprint and its checkout, or that it has none on this machine, then each other workspace with a checkout below the folder, as the pointer names it; nothing in any other folder. Past 10,000 characters it says how many repos it leaves out, those without a checkout first;
- a third `SessionStart` hook that prints the active notices ([conventions.md](conventions.md) §4.3), as `factory notices` does: in a registered repo, those that apply to it; in a session started inside a listed workspace, or in a folder outside any repo that holds registered repos, all of them, each narrowed one labelled with its repos; nothing in any other folder, or when none is active. Each is separate because Claude Code cuts each hook's output at 10,000 characters and shows only a preview past that, so a long `CLAUDE.md` would hide the repos and the notices;
- `permissions.additionalDirectories` with each workspace, so the session can read it;
- a `PreToolUse` guard on `Write|Edit` that refuses new factory files in repos registered at `none`, found the same way (files the team already tracks stay editable).

The hooks are `factory hook <name>`, run through the launcher (from the release's folder where there is no launcher), and do nothing on any error. Run the command again after `factory init` adds a workspace or after an upgrade; `--remove` takes the hooks, skills and deny rules out.

**Copilot CLI** ([research](../knowledge/research/copilot-cli-adapter.md)): `factory adapter copilot` ([adapters/copilot](../adapters/copilot/README.md)) writes the same hooks at user level, `factory hook repos` included, and lists the factory skills and each published upstream skill as folders, without the forked originals. Three things differ from Claude Code: a session hook's text reaches the model only as JSON (`factory hook session-start --json`), a guard that cannot run blocks every edit, so its command first checks that the program is there, and no setting gives sessions read access to the workspace, so Copilot asks once per repo.

The workspaces on a machine are listed, one path per line, in `${XDG_CONFIG_HOME:-~/.config}/factory/workspaces`, written by `factory init` (TASK-19). The first entry is the **default workspace**: the place `factory register` suggests, and the one commands use in a folder outside any repo, writes included, unless only another listed workspace registers repos checked out below that folder ([decision-23](../backlog/decisions/decision-23%20-%20Outside-any-repo-a-command-or-session-works-in-the-workspace-its-folder-resolves-to-and-may-write-there.md), [user-guide.md](user-guide.md) §4). In a repo nobody has registered, the hooks and the guard do nothing. Starting in the workspace with `--add-dir` keeps working.

> [!note] Facts behind this (Claude Code 2.1.346)
> A product repo added with `--add-dir` does not load its `CLAUDE.md`, unless `CLAUDE_CODE_ADDITIONAL_DIRECTORIES_CLAUDE_MD=1` is set; directories added through settings never load theirs. Imports from outside the project wait for a one-time interactive approval. Print mode loads no project `CLAUDE.md` in an untrusted folder.

## 6. How the factory is invoked

Two ways in, split by kind of work, the same with every AI tool:

- **The `factory` command** (terminal) does machine operations: set up a machine (`install`, `doctor`, `releases`, `adapter`), a workspace (`init`, `refresh`) and its repos (`register`, `footprint`, `map`); check and read the work (`index`, `next`, `links`, `view`, `notices`, `issue`); keep a change's tasks in step (`tasks-md`, `relink`); and report tokens (`usage`, [usage-report.md](usage-report.md)). `factory help` prints the full list.
- **Skills** (inside the AI tool) do the thinking: they gather what is needed by talking to the person. Mechanical, repeated or checkable work goes through a command (`factory`, `backlog`, `openspec`). Writing a command would add nothing to (an idea's Requirements, a proposal, delta specs, a glossary entry) is done freeform, and always ends in the checks that apply (`factory index`, `openspec validate --strict`, `factory tasks-md`), fixing what they report. A freeform step skills keep repeating becomes a command (decision-17).

**`/factory` is the front door.** It reads the workspace state (`factory.yml`, the repo doc, `factory next`, open OpenSpec changes) and names the exact next command to type. For steps the factory has forked it names the factory skill; for the rest of upstream's flows it defers to the upstream router `ask-matt` instead of copying its map, and adds only what upstream cannot know: footprint, stores, maps and the workspace.

**A person starts each flow.** The upstream orchestrators (`wayfinder`, `implement`, `triage`, `to-questionnaire`) are user-only by design and stay that way, and so are the factory skills that start a flow (all but `factory-glossary`, which `factory-grill` calls, and `factory-retro`, which a plain request for a look back loads): they publish to issue trackers and start work, so a human decides when. No skill can start them, so `/factory` recommends rather than chains. Inside a flow, agents work on their own (for example, `/implement` builds the slices it is given, running `tdd` and `code-review` without further prompts). `/factory` hands it the current `ready-for-agent` frontier.

**Same names everywhere.** Factory skills live in the toolkit's `skills/` folder, one `factory-<verb>/SKILL.md` each (frontmatter `name: factory-<verb>`) with its `agents/openai.yaml`; the front door is `factory/SKILL.md`. The folder's `.claude-plugin/` manifests make it a Claude Code marketplace with one plugin, `factory`; they are Claude Code specific and other tools ignore them. In Claude Code a skill runs as `/factory-<verb>`, or `/factory:factory-<verb>` when another command claims the bare name (checked with Claude Code 2.1.352). In Copilot CLI it runs as `/factory-<verb>` too, since its adapter lists skill folders and not the plugin. Factory skills are written once as `SKILL.md`, named `factory-<verb>`, and use upstream's two-flag pattern (`disable-model-invocation` in `SKILL.md`, `policy.allow_implicit_invocation` in `agents/openai.yaml`) so a skill is user-only in every tool or in none. Adapters only install them and wire the context pointer; where a tool has no slash commands, its adapter says how to invoke a skill by name. The one usage table is in [workflow.md](workflow.md) §9; adapters may add syntax notes, never a different flow.
