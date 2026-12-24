---
name: factory-register
description: Add a product repo, or the repos picked from a folder, to a workspace, after asking about its team and footprint.
argument-hint: "<path to the repo, or to a folder of repos>"
disable-model-invocation: true
---

# Factory Register

Settle where a repo belongs and how much of the factory its team lets in, then run `factory register`. The command does the writing; this skill gets its inputs right, because moving a repo afterwards is work.

Given a folder that holds many repos rather than one repo, follow [FOLDER.md](FOLDER.md) instead: it says which of these steps each repo still needs.

## 1. Look before asking

- The repo: the argument, or the git repo the session is in. Read its `origin` (`git -C <repo> remote get-url origin`), its README's opening, and who commits to it (`git -C <repo> shortlog -sn --since="1 year ago" HEAD`).
- Where the team tracks work: open issues and who writes them, issue numbers in recent commits and PRs, links in the README or contributing guide. The toolkit has a tracker doc for each `issue-tracker-<tool>.md` in the folder `factory path templates/agents` prints.
- What the team already has: `openspec/`, `backlog/`, `groma/`, `docs/adr/`, `GLOSSARY.md`, a contributing guide, any rule on AI use.
- The workspaces on this machine: `${XDG_CONFIG_HOME:-~/.config}/factory/workspaces`, one path per line, the first being the default. Each one's `factory.yml` gives its `kind`, and its `knowledge/repos/` the repos it has.

A repo doc registers this repo when its `resource` is the repo's `origin` (the SSH and HTTPS forms are equal). A repo with no `origin` is matched by the checkout path in `${XDG_CONFIG_HOME:-~/.config}/factory/checkouts`.

If a workspace already registers the repo, say which and stop. If only its folder is new here (it moved, or this is a second machine), run `factory register <repo> --name <id>` first: it records the path and changes nothing else. With no workspace on the machine, name `factory init <folder>` (terminal) and stop.

## 2. Ask

Ask these together, each with what you found and a recommended answer:

1. **Team.** Who works on this repo, who is its contact, and do they allow AI-assisted work? A team that forbids it ends the flow here: the repo is not registered. A required disclosure text becomes `ai_disclosure`.
2. **Workspace.** The widest one that works on this repo: a team's repo belongs in the team's workspace if it has one. An employer's code belongs in a workspace that stays on the employer's infrastructure, or local only: ask where the workspace is kept when the repo is an employer's.
3. **Footprint.** Whether the team has agreed to factory files in their repo:
   - `none`: not agreed, or not asked. Everything stays in the workspace, and teammates see only normal branches and PRs. Recommend this unless the team said yes.
   - `specs`: the team keeps specs, glossary and map beside the code; tasks stay on the repo's board in the workspace, or in their own tracker.
   - `full`: the team also keeps its tasks in the repo. Recommend this for a repo the person works on alone.

   `specs` and `full` write files into the repo, so take them only on a clear yes from whoever can speak for the team.
4. **Tracker**, at `none` and `specs`. Which tool owns the status of the team's work. Recommend the team's own issue tracker where it has one in use, and Backlog.md for a repo the person works on alone. For another tool than Backlog.md, settle the project that holds the issues too: the one in `origin`, unless the repo is a fork or its issues live elsewhere. A tool the toolkit has no tracker doc for is registered as Backlog.md, with the team's tracker named in the repo doc.
5. **Map.** Recommend the default, a groma map: agents read less code with it. At `none` it adds a `.groma` symlink to the repo and a line to `.git/info/exclude`, which git does not show. A person who wants nothing at all in the folder takes `--no-map`; agents then read more code. `factory map <id>` sets the map up later.

Done when every question has the person's answer.

## 3. Register

```sh
factory register --workspace <workspace> --footprint <none|specs|full> [--name <id>] [--prefix <short>] [--tracker <tool> [--tracker-project <host>/<owner>/<repo>]] [--no-map] <repo>
```

Pass `--name` only when the folder name would be a poor or taken id: it becomes the repo's doc, folder in `targets/` and store id. The repo gets a board of its own whose task IDs start with a short of at most 5 letters, taken from the name (`TeensyPilot` gives `TP-1`): tell the person the short register prints. Pass `--prefix` when they want another, or when register refuses because another board has it; it cannot be changed once the board has tasks. Pass `--tracker` for a tool other than Backlog.md, and check the project register prints; `--tracker-project` corrects it. If the command refuses, fix the cause it names. Pass on every warning, scanner errors included. For a repo with no `origin`, tell the person that moving the folder needs `factory register <new path> --name <id>`, since it is found by its folder until it has an `origin` and the repo doc's `resource` holds that URL.

Then complete `knowledge/repos/<id>.md`: *What it is*, *Owner and contacts* and *How to get context* from steps 1 and 2, linking the team's existing docs, ADRs and tracker by URL; `ai_disclosure` if there is one.

At `specs` without `--tracker`, register writes no tracker doc: record in the repo doc where the team's tasks live.

## 4. Check

Run `factory index --workspace <workspace>` and fix what it reports about the repo. At `none`, `git -C <repo> status --short` shows nothing new.

With a team tracker, run `factory issue <issue URL>` on one existing issue: it prints the issue's title and state. If it fails, pass on what it says, usually a login the person must do.

You are done when these hold and the repo doc has no empty section. Show the person the files to commit in the workspace and, at `specs` or `full`, the new files in the repo, which go through the team's normal review.

## 5. Offer the playbook

Registration is complete. Offer the playbook once: `/factory-playbook <repo>`, for the person to type, writes how this repo is tested, released and operated. It is optional; when they decline, drop it and report nothing missing, since the factory follows its default for those stages. Then name the next step: `/factory-grill` with an idea for the repo.
