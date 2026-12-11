---
type: convention
title: Distribution
description: How the factory is installed, pinned, checked and upgraded, and how adapters make it run on each AI tool.
status: draft
tags: [distribution, install, adapters, doctor]
---

# Distribution

The factory is a distribution, much like a Linux distribution: it ships its own skills for the gaps, plus a pinned set of upstream tools it installs and uses as they are.

## 1. What it pins

A lockfile in the toolkit (YAML) lists every dependency at an exact version:

| Dependency | Pinned by | Required |
|---|---|---|
| Matt Pocock skills | commit sha | yes |
| Backlog.md CLI | npm version | yes |
| OpenSpec CLI | npm version | yes |
| groma.md CLI | npm version | optional until its trial passes |

Node is required only because Backlog.md and OpenSpec are npm packages. The Pocock skills are used unmodified; anything the factory needs differently goes through their own config files. They are forked only if a needed upstream change is refused, and the reason is then recorded as a decision.

## 2. Install

- One install command per adapter. The shared part is a small POSIX shell script that reads the lockfile; each adapter adds its own steps (for example, installing the skills into that AI tool).
- Pinned tools go into a **factory-managed folder per user**, one per toolkit release, never `npm i -g`. Two workspaces on different toolkit versions can coexist, and versions the user installed themselves are untouched. Global installs are opt-in.

## 3. `doctor`

`doctor` checks the machine against the workspace's `factory.yml`:

- reports anything missing or out of date and offers to fix it, asking before any global install;
- registers every OpenSpec store the workspace lists (registration is per machine);
- reports groma as missing without failing.

## 4. Upgrades

Upgrading means bumping the toolkit version in a workspace's `factory.yml`. `doctor` then installs the matching pins, and each release's notes list any migration the workspace needs. A workspace never upgrades silently.

## 5. Adapters and the session context

Skills read their config through a pointer in the agent's context, never through files in the product repo. Each adapter says how its AI tool gets that pointer.

> [!question] Guess
> Claude Code adapter: start sessions in the workspace with the product repo added as a working directory, so the workspace `CLAUDE.md` loads and points at `targets/<repo>/agents/`. Not yet tested live.

> [!question] Guess
> Open: how people invoke the factory, and how that stays the same across AI tools. Proposal under discussion with the owner; see the [design review](../knowledge/research/design-review-2026-12-10.md).
