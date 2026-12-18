---
type: idea
title: Shipping the factory's own skills
description: Where factory skills live, how releases and adapters ship them, and leaving out forked upstream originals.
status: promoted
stage: requirements
priority: high
tags: [skills, distribution, adapters, install]
repos: []
---

## Problem

decision-17 makes the factory own the skills that carry its flow, but there is no way to ship one. The release carries only the pinned upstream skill repos (`skills/<name>/` at a sha), and `factory adapter claude-code` installs each of those that is a Claude Code plugin marketplace. No factory skill exists, no folder is set aside for one, and nothing packages, installs or checks one.

Every `Skill:` task waits on this without saying so: `/factory` (TASK-58), `/factory-register`, `/factory-footprint`, `/factory-promote` (TASK-54), `/factory-landscape`, the forks `/factory-slice` (TASK-126), `/factory-grill` (TASK-127) and `/factory-glossary` (TASK-132), and `/factory-retro` (TASK-139). Found while slicing the retrospectives change (TASK-135).

decision-17 also says the install leaves out the upstream original of each forked skill (`grill-with-docs`, `to-tickets`, `domain-modeling`), so two skills never compete for one request (TASK-133). That is the same intent, so it belongs here.

## Idea

### 1. A folder in this repo, shaped like upstream's

Factory skills live in one folder of this repo, for example `skills/`, as `skills/factory-<verb>/SKILL.md` (distribution §6), with a Claude Code plugin manifest (`.claude-plugin/marketplace.json` and a plugin) like `mattpocock-skills` has. The adapter already installs every skills repo in the release that is a plugin marketplace, as a `directory` marketplace with its plugins enabled, so a factory marketplace would install with little or no adapter change. Skills would show as `factory:<skill>` or similar.

### 2. The release carries it

The release workflow copies the folder into the release next to the pinned upstream repos. `factory.lock.yml` needs no pin for it: it ships with the toolkit's own version.

### 3. Leaving out forked originals

Upstream ships every skill in **one** plugin (`mattpocock-skills`, source `./`), so `enabledPlugins` cannot turn off single skills. Options:

- **a.** At install, write a filtered copy of the upstream repo (all skills but the forked ones) and register that as the marketplace instead.
- **b.** A Claude Code setting that hides single skills, if one exists.
- **c.** Leave the originals installed and rely on the forks' descriptions to win.

### 4. Doctor

`factory doctor` reports a factory skill missing or older than the release, and an upstream original of a forked skill found installed.

## Why now

Nine planned skills, and the retrospectives change, wait on it.

## Requirements

Settled by grilling (with domain-modeling) on 2026-12-17. Facts from the Claude Code docs: [skills](https://code.claude.com/docs/en/skills), [plugins/loading](https://code.claude.com/docs/en/plugins/loading.md), [plugins/cli-reference](https://code.claude.com/docs/en/plugins/cli-reference.md), [create-marketplace](https://code.claude.com/docs/en/plugins/create-marketplace.md).

1. **Terms.** *Factory skill*, *Fork* and *Upstream skill* are in `GLOSSARY.md`.
2. **Folder.** `skills/` at the repo root is a Claude Code marketplace holding one plugin, `factory`. Each skill is a `factory-<verb>/SKILL.md` with `name: factory-<verb>` in its frontmatter, plus `agents/openai.yaml` (the two-flag pattern, distribution §6). The `.claude-plugin/` manifests are committed and labelled Claude Code specific; other tools ignore them.
3. **Shipped with the toolkit.** Factory skills carry the toolkit's version, with no pin in `factory.lock.yml`. `factory install` copies `skills/` into the release's `toolkit/skills/`, like `templates/`.
4. **Claude Code install.** `factory adapter claude-code` registers the release's `toolkit/skills/` as a `directory` marketplace and enables the `factory` plugin, as it does for upstream; `--remove` takes both out. `/factory:factory-<verb>` always works. The bare `/factory-<verb>` should work when no other command claims the name; if a hands-on check shows it does not, the docs and usage table use the long form.
5. **Trying a checkout's skills.** `claude --plugin-dir <checkout>/skills/<plugin>`: the session copy replaces the installed plugin, and `/reload-plugins` picks up edits. This repo's `CLAUDE.md` says so next to the CLI shim.
6. **Forked originals left out.** `factory.lock.yml` gets a `forks:` list under each skills repo, and each fork also carries a provenance note (upstream skill, the upstream commit last reviewed, MIT notice). The adapter writes a permission deny rule `Skill(<plugin>:<skill>)` for each listed fork, and `--remove` takes them out. The rule matches by name, so it also covers a copy of the same plugin installed outside the factory. `skillOverrides` is not used: it does not affect marketplace plugins.
7. **Doctor.** It reports a factory skill missing or older than the release, a listed fork whose deny rule is missing, and an upstream skills plugin installed outside the factory. The last is information only: doctor never removes a person's own install.
8. **First slice.** The folder, the install copy, the adapter registration and the deny rules from `forks:`, tested with a fixture skill. Each real factory skill lands in its own task, depending on this change.
9. **Out of scope.** Other tools' adapters (TASK-85; the folder keeps `SKILL.md` and `agents/openai.yaml` portable). Model tiers in skill frontmatter (TASK-86).

> [!question] Guess
> That the bare `/factory-<verb>` works for a plugin skill whose frontmatter sets `name:`. The docs state it for `name:` in general, not for plugins. Checked hands-on in the first slice.

> [!question] Guess
> That a deny rule stops the model from loading a forked original. The docs say deny rules control which skills Claude invokes, but not whether typing it or the `/` menu is affected. Checked hands-on; the fallback is installing a filtered copy of upstream.
