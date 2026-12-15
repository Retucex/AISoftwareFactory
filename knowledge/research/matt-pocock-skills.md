---
type: research
title: Matt Pocock skills vs the factory design
description: What each mattpocock-skills skill does, where it overlaps or conflicts with the factory, and what to adopt.
status: stable
stage: research
tags: [skills, reuse, mattpocock, openspec, backlog-md]
repos: []
stale_after: 2027-03-10
sources:
  - title: mattpocock/skills v1.3.1 (installed plugin, README, SCOPE, GLOSSARY, skills/, .agents/adr/, .out-of-scope/)
    resource: https://github.com/mattpocock/skills
---

## Question

The `mattpocock-skills` plugin (v1.3.1) is installed and covers much of the same ground as the factory. What does each skill do, where does it overlap or conflict with the [conventions](../../docs/conventions.md) and [org architecture](org-architecture.md), and should the factory reuse, adapt or ignore it?

## Findings

### Philosophy

- Its README positions the set *against* process-owning frameworks (GSD, BMAD, Spec-Kit): "they take away your control". It aims to be small, composable skills that work with any model.
- Skills are split into **user-invoked** (orchestrators, only run when typed) and **model-invoked** (reusable disciplines the agent can reach for on its own). A user-invoked skill may call model-invoked ones, never another user-invoked one.
- Per-repo config sits behind one seam. `/setup-matt-pocock-skills` writes `docs/agents/issue-tracker.md`, `triage-labels.md` and `domain.md`, plus an `## Agent skills` block in `CLAUDE.md`/`AGENTS.md`. Every other skill reads only those files, so it never needs to know which tracker is in use.
- ADR-0001 sorts skills into **hard dependencies** on that config (to-spec, to-tickets, triage: output is wrong without it) and **soft dependencies** (tdd, diagnosing-bugs: output is only fuzzier without it).
- It ships to Claude Code, Codex and Copilot as plugins and to other agents through skills.sh. Version pins move by sha. Codex drops symlinks on install.
- Only GitHub, GitLab and local markdown trackers are first-class. Everything else, Backlog.md included, uses the **Other** option: a prose description of the workflow.
- New skills are closed to contributions. It is curated upstream, so treat it as a dependency, not a project to contribute to.

### Skill by skill

| Skill | What it does | Factory counterpart | Fit |
|---|---|---|---|
| grilling, grill-me, grill-with-docs | Interview by design-tree rounds; grill-with-docs also updates the glossary and ADRs | Requirements gathering, raising `question` docs | **Adopt as-is.** Exactly the requirements method we lacked. |
| domain-modeling | Challenge terms, write `GLOSSARY.md` and ADRs inline | Product glossary (decided: follows specs); ADRs in `backlog/decisions/` | **Conflict on location:** hard-codes root `GLOSSARY.md` and `docs/adr/`. Its layout is configurable through `docs/agents/domain.md`. |
| setup-matt-pocock-skills | Writes per-repo agent config into the repo | `repos/` doc plus adapter install | **Conflict:** writes into the repo, which breaks zero footprint at `none`. Its seam is what we need, though. |
| to-spec | Turns the conversation into a spec (problem, solution, user stories, implementation decisions, testing decisions, out of scope), published as an issue | OpenSpec `proposal.md` and spec deltas | **Overlap.** Two spec formats. Its *testing seams* step and its sections are worth keeping; its storage is not (issues are not living specs). |
| to-tickets | Splits work into tracer-bullet vertical slices with blocking edges, published to the tracker | "One Backlog.md task per change" | **Improves ours.** Vertical slices plus native dependencies replace one task per change. |
| wayfinder | A large effort becomes a *map* (destination, decisions so far, not yet specified, out of scope) plus *decision tickets* typed research/prototype/grilling/task, each HITL or AFK, worked from the frontier | `idea` docs, `question` docs, Backlog.md task questions | **Improves ours.** Same idea, more developed. It runs on any tracker that has a "Wayfinding operations" section. |
| triage | State machine: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`; adds an AI disclaimer to every comment | Nothing; we have no intake step | **Gap filled.** `ready-for-agent`/`ready-for-human` is the AFK/HITL signal Backlog.md statuses lack. |
| research | Background agent, primary sources, cited markdown "where the repo keeps notes" | `research` OKF type | **Adopt.** Point it at `knowledge/research/` and the template. |
| to-questionnaire | Writes a markdown questionnaire for the one person who can answer | Cross-team asks through the other team's channel | **Adopt.** This is the outbound format for asks to non-adopters. |
| pr | PR body: summary visual, before/after evidence, merge danger (one- or two-way door, blast radius) | "Good PR descriptions drawn from the spec" | **Adopt.** At `none`, never link the private spec. |
| implement, implement-spec, tdd, code-review | Build from tickets on the frontier; TDD at agreed seams; review against Standards and Spec | Build and test stages | **Adopt.** The Spec axis of code-review should read the OpenSpec change. |
| improve-codebase-architecture, codebase-design | Finds opportunities to deepen modules | groma map (the *what*); this is the *how good* | **Complement.** No overlap. |
| handoff, ask-matt (phase boundaries), wait-what | Context management between phases | Principle 5, token-lean | **Adopt.** Handoff files go to tmp, never the workspace. |
| retro, writing-for-agents | Improve the agent environment; how to write skills | Maintenance of the toolkit itself | **Adopt** for writing factory skills. |
| prototype, diagnosing-bugs, wizard | Throwaway prototypes, a debugging loop, human-step scripts | Design, operate | **Adopt.** No conflict. |

### What the factory still adds

None of the skills handle any of these:

- workspaces outside the repo;
- footprint levels;
- **living** specs (OpenSpec deltas);
- multi-repo landscapes and the aggregator;
- registering a repo and moving it between footprint levels;
- org stores;
- bridging trackers without forcing teammates to adopt.

That is the factory's real scope.

## Recommendation

Make the factory a **thin layer over composable skills** rather than a process of its own:

1. Depend on the plugin, pinned, as an upstream.
2. Supply its config seam from the workspace: issue-tracker and domain docs generated per repo from the `repos/` doc, kept in the workspace at `none`.
3. Keep OpenSpec as the spec owner but borrow to-spec's sections.
4. Run to-tickets and wayfinder on Backlog.md through a Backlog.md tracker doc.
5. Write only the skills nothing else covers: register a repo, change its footprint, promote an idea, aggregate the landscape.

The open decisions are in the grilling round that follows this note.

> [!note] Checked 2026-12-10 (docs only)
> The skills' config can come from context alone. `to-tickets`, `to-spec`, `triage` and (since its fix) `wayfinder` never name a path. They resolve the tracker through the `### Issue tracker` block in `CLAUDE.md`/`AGENTS.md`, which "points at the tracker doc wherever it lives" (plugin CHANGELOG; skill text: "should have been provided to you"). So a workspace or user-level `CLAUDE.md` that points at `targets/<repo>/agents/*.md` should work with nothing in the product repo. Exception: `setup-matt-pocock-skills` writes into the repo, so the factory must not run it at footprint `none`.

> [!question] Guess
> Not yet tested in a live session: that Claude Code loads a workspace `CLAUDE.md` when the session runs inside the product repo. A parent-directory or user-level `CLAUDE.md` loads; a sibling folder does not, so the adapter may need to inject the pointer.
