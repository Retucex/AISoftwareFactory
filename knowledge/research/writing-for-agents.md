---
type: research
title: Writing for agents across the factory
description: What writing-for-agents prescribes, each agent-facing factory file checked against it, and what to change.
status: stable
stage: research
tags: [agents, writing, tokens, skills]
repos: []
stale_after: 2027-03-13
sources:
  - title: writing-for-agents SKILL.md, mattpocock-skills v1.3.1 (24fe0ef), as installed by toolkit 0.1.1
    resource: https://github.com/mattpocock/skills/tree/24fe0ef7737efae15c87225755e9f6f5965e4888/skills/productivity/writing-for-agents
  - title: writing-for-agents SKILL-MECHANICS.md, same tag
    resource: https://github.com/mattpocock/skills/blob/24fe0ef7737efae15c87225755e9f6f5965e4888/skills/productivity/writing-for-agents/SKILL-MECHANICS.md
  - title: Reference-task benchmark results, docs/benchmarks.md §4.5
    resource: ../../docs/benchmarks.md
---

# Writing for agents across the factory

TASK-26. [Matt Pocock skills](matt-pocock-skills.md) adopted writing-for-agents for writing factory skills; this checks whether it should govern all of the factory's agent-facing text, and where that text breaks it today.

## Question

What does the skill prescribe, which factory files does it apply to, where do they break it, and should it be the house rule for agent-facing writing?

## Findings

### 1. What the skill prescribes

Read from the pinned copy (v1.3.1): `SKILL.md` (about 1,800 words) and `SKILL-MECHANICS.md` (about 400). Its frame: a document is predictable when the agent takes the same *process* every run, not when it produces the same output. The levers, in its own terms:

| Lever | What it says | General or Claude-specific |
|---|---|---|
| **Context pointer** | A line in an always-loaded file that names other material is a pointer; its *wording* decides when the agent reaches the target. State what the material is and list one trigger per **branch** (a distinct case). A must-have target behind a weak pointer is a variance bug: sharpen the wording before inlining. | General |
| **The two loads** | **Context load** (always-loaded tokens and attention, paid every turn) against **cognitive load** (the human as the index of which docs exist). Spend cognitive load only where human judgement matters. | General |
| **Information hierarchy** | Three rungs: in-file steps, in-file reference, disclosed reference (another file, behind a pointer). **Progressive disclosure**: inline what every branch needs, disclose what only some branches reach. **Co-location**: keep one concept's definition, rules and caveats under one heading. **Sprawl** is the failure: too long even when every line is live. | General |
| **Completion criteria** | Every step ends on a criterion that is clear (done is distinguishable from not done) and demanding ("every modified model accounted for"). Vague bounds invite **premature completion**; sharpen the bound first, and split the sequence across a real context boundary only if the rush is observed. | General |
| **When to split** | By sequence (later steps tempt the agent to rush the current one), or by invocation (skills only). | General; invocation split is skill-specific |
| **Leading words** | A pretrained concept repeated as a token (*tight*, *red*, *tracer bullets*) anchors behaviour in few tokens; prefer an existing word to a coined one. Hunt restatements to collapse into one. | General |
| **Negation** | A prohibition makes the forbidden behaviour more available. State the positive target; keep a prohibition only as a hard guardrail, paired with the positive. | General |
| **Pruning** | One **single source of truth** per meaning; the environment (config, `--help`, layout) is a source too, so restating it is a **cache** worth keeping only for what lookup cannot find (unwritten conventions, reasons, gotchas). Check every line for relevance; prune **sediment**; delete **no-ops** (instructions the model already follows), tested by running the document, not by debate. | General |
| **Skill mechanics** | A model-invoked skill keeps a `description` (permanent context load, autonomous reach); a user-invoked one sets `disable-model-invocation: true` (zero context load, the human remembers it). Pick model invocation only when the agent or another skill must reach it. A **router skill** is one user-invoked skill that names the others. | Claude Code / Agent Skills frontmatter; the trade itself is general |

Almost all of it is general advice about prompts any model reads. The Claude-specific parts are the frontmatter keys and the `AGENTS.md`/`CLAUDE.md` file names; the factory already isolates those in the adapter (decision-5).

### 2. Agent-facing files and the gaps found

"Agent-facing" means an agent reads it as instructions: always loaded, injected by a hook, or reached through a pointer. Human-only docs (`README.md`, `docs/user-guide.md`, `docs/distribution.md`, `docs/usage-report.md`, `docs/benchmarks.md`, `adapters/claude-code/README.md`) are out of scope except where an agent is pointed at them.

| File | Load | Gaps against the skill |
|---|---|---|
| `CLAUDE.md` (this repo) | Always, here | Mostly sound: each rule leads with a bold leading phrase, the Tools section caches only gotchas the environment does not confess (`eval`, the stale-build refusal, the bench cost rule). Rule 5 ("Save tokens") packs four meanings into one rule and restates [conventions.md](../../docs/conventions.md) §6 (duplication; acceptable as the always-loaded summary, but the two can drift). Rule 3 is a pointer whose branches are clear. |
| `templates/workspace/CLAUDE.md` | Always, in every workspace session; injected by the session-start hook into product-repo sessions | **No index-first rule** (fixed in a48c6cc, rule 10; see §4). **The domain-modeling sentence exists three times**: rule 1, `domain-none.md`, and the hook's own line, and a product-repo session at footprint none gets the hook line *and* rule 1, so the same meaning is in context twice. The **Toolkit pointer** ("Conventions and workflow: `docs/`") names the material but no branch, so nothing says when to open `workflow.md` versus `conventions.md`. Rule 5 steers by negation ("PR descriptions never mention the factory") with no positive target. |
| `templates/agents/issue-tracker-backlog.md` | Disclosed; read when a Pocock skill touches the tracker | Long (about 930 words) and partly a cache of `backlog --help`, but most lines are gotchas lookup cannot find (real newlines in `-d`, `--dep` replaces, archived tasks still block, run from the workspace). Keep. The Wayfinding section is a branch only `/wayfinder` reaches, a disclosure candidate, but upstream reads it from this file by name, so it stays. |
| `templates/agents/domain-none.md` | Disclosed; read by domain-modeling, grilling, implement and others | Sound: steps first, then reference; the "Where new terms and decisions go" section is the right single source for the footprint-none redirect. Its two `never` lines are paired with the positive target. |
| `templates/agents/domain-repo.md`, `standards.md`, `triage-labels.md` | Disclosed | Short and on-purpose; no gaps. |
| `templates/*.md` (idea, research, question, repo, repo-glossary) | Read when making a doc | Frontmatter skeletons; no prose to break the skill. |
| `docs/workflow.md`, `docs/conventions.md` | Disclosed, through the pointers above | Written for people and agents alike. Sized for sprawl (about 1,850 and 2,350 words) but numbered headings let an agent read one section; the gap is the pointer into them, not the files. conventions §6 holds the token-lean rules, but nothing installed into a workspace points an agent at §6 (see §4). |
| `GLOSSARY.md`, `templates/workspace/GLOSSARY.md` | Disclosed | The factory's leading words (*workspace*, *footprint*, *slice*, *store*). This is the skill's lever already in use: keep terms as single tokens across docs and prompts. |
| Session-start hook output (`HookCommand.cs`) | Injected, every session in a registered repo | Duplicates the domain-modeling line, as above. Otherwise short and positive ("they go in the workspace"). |
| Factory skills (`/factory`, `/factory-register`, ...; [workflow.md](../../docs/workflow.md) §8) | None yet (TASK-43 is the first) | Apply SKILL-MECHANICS when they are written: they are all started by a person (§9, "A person starts each flow"), so **user-invoked**, no context load, and `/factory` is already the skill's **router skill** ("the front door; names the next command"). |
| Subagent definitions, prompts | None yet | Nothing to check. |

> [!question] Guess
> That the domain-modeling line appearing twice changes behaviour is unmeasured; the skill counts duplication as a cost (tokens and inflated prominence), and both copies agree, so it is a maintenance risk more than a variance one.

### 3. Is it worth a rewrite?

No file needs a rewrite. The gaps are a handful of lines, and rule 5 (save tokens) and the benchmark both argue for small, measured edits over a restyle: the bench shows that one sentence (the closing rule, 6b8d320) moved pass^k from 0 to 1 on all three reference tasks, so wording matters, and each change should be shown with the bench rather than assumed.

### 4. Frontmatter and index first (AC 5)

The skill would call conventions §6 ("Start from `knowledge/index.md`... read frontmatter first") disclosed reference behind no pointer: nothing a workspace session loads mentions it. This repo's `CLAUDE.md` carries it (rule 5); the installed workspace `CLAUDE.md` did not, and the research reference task showed the result: a median of 10 whole-file reads, with about 1.8k tokens a run of bodies the index already summarised.

Change a48c6cc adds rule 10 to the workspace template, the one file every workspace session loads and the hook injects into product-repo sessions: "**Index first, then bodies.** To find what the workspace knows, read `knowledge/index.md` (one line per doc, from its frontmatter), then open only the docs whose description bears on the question. For any other doc, read its frontmatter or headings before the whole file." It is phrased as the positive target, per the skill. The other installed files need nothing: the `agents/` docs are narrow pointers that name exact files, and there are no factory skills or subagents yet (TASK-43 should carry it).

**Smoke run** (one trial per task, Haiku, a48c6cc, 2026-12-13, $0.031): all three tasks pass. The research agent read the index but in the same `cat` batch as the docs, then the remaining docs whole: 13 whole-file reads, 1.9k avoidable tokens, no better than the median of 10 before the rule. One trial says nothing about a median, but it shows the failure mode: the agent reads the index *alongside* the bodies, not *before* them, so the rule's sequence is not followed.

> [!question] Guess
> Likely causes, untested: (a) with five short docs, reading everything is a rational choice for a small model, so the fixture is too small to reward index-first; (b) the rule is reference, not a step with a completion criterion, so it loses to the task's pull. A measured run (3 trials of the research task, ideally with a larger knowledge base) is what settles it.

**Measured** (TASK-46, 3 trials, 4c96b0a, $0.030): 3/3 pass. Whole-file reads 5, 7 and 11 (median 7, against 10 before the rule), avoidable 1.4k tokens (1.8k before), weighted median 80.6k (80.2k before). Every run read the index first or alongside; two of three still opened every knowledge doc. The rule helps a little at best, and on this fixture the bodies are under 2% of a run's cost, so neither rewording it as a step nor growing the fixture is worth the spend now. **Kept as written.** Revisit if a real workspace's knowledge base grows large enough for whole reads to show in `factory usage`.

## Recommendation

1. **Make writing-for-agents the house rule for agent-facing text** (skills, `CLAUDE.md` files and their templates, the `agents/` docs, hook output, prompts and subagents), applied as edits that are measured, not as a restyle. Record it as a decision; the rule itself lives in [conventions.md](../../docs/conventions.md) as a short section that points at the pinned skill rather than copying it, with one pointer line in this repo's `CLAUDE.md` (rule 3 already sends agents to conventions). Skills follow SKILL-MECHANICS.
2. **Keep the index-first rule** in the workspace template (a48c6cc), and measure it before strengthening it (follow-up task).
3. **Small fixes as follow-ups**: one source for the domain-modeling line; branches in the Toolkit pointer; a positive target for the PR-description rule.
