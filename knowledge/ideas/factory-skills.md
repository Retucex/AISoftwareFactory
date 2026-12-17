---
type: idea
title: Shipping the factory's own skills
description: Where factory skills live, how a release carries them, how adapters install them, and leaving out forked upstream originals.
status: new
stage: ideation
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

<!-- Grilling's result goes here. -->

Open questions for grilling:

- **Folder and name.** `skills/` at the root (it already holds nothing), or `tools/skills/`, or inside the adapter? The marketplace and plugin name (`factory`)?
- **Stack agnostic.** `SKILL.md` is shared across tools; the plugin manifest is Claude Code's. Does the manifest live with the skills, or does the Claude Code adapter generate it at install? What does the Codex adapter (TASK-85) need?
- **Leaving out originals.** Which of options a, b or c above?
- **Other copies.** A person may also have the upstream skills installed outside the factory. This machine does: this session's `mattpocock-skills` come from Claude Code's official plugin marketplace, not the release. Does doctor warn about that, and can the factory do anything about it?
- **Working on a skill.** In a checkout, how does a session try an edited skill before a release, the way the `tools/factory/factory` shim runs the checkout's CLI?
- **Model tiers.** decision-13 puts a tier in each factory skill's frontmatter; does this change set that up, or leave it to TASK-86?

> [!question] Guess
> That Claude Code has no setting to hide one skill of an enabled plugin (option b). Not checked.

> [!question] Guess
> That a second `directory` marketplace installs alongside `mattpocock-skills` with no adapter change. The adapter's code suggests so (it enumerates every folder under the release's `skills/`), but the release layout for a skills folder that is not a git checkout at a pin is not checked.
