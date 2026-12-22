---
type: research
title: What decisions are for in the workflow (TASK-160)
description: Each step that writes, reads or checks decisions, whether to keep it, and what counts as a decision.
status: stable
stage: research
tags: [workflow, decisions, backlog-md, openspec]
repos: []
stale_after: 2027-06-19
sources:
  - title: TASK-160, the review this answers
    resource: ../../backlog/tasks/task-160%20-%20The-role-of-decisions-in-the-workflow-is-reviewed-and-settled.md
  - title: Workflow §2, §3 and §6
    resource: ../../docs/workflow.md
  - title: Conventions §5.1, links between items
    resource: ../../docs/conventions.md
  - title: The index spec, which holds the checks
    resource: ../../openspec/specs/index/spec.md
---

## Question

Decisions touch most steps of the workflow. Do they earn that upkeep, and what is a decision for, next to specs, proposals, conventions and `CLAUDE.md` rules?

The owner confirmed this scope on 2026-12-21. The owner agreed the recommendation the same day.

## Findings

Counted on 2026-12-19, over 20 decisions and 29 changes.

1. **Most changes build no decision.** 24 of the 29 proposals say `Decisions: none`; 5 name one.
2. **The `no change:` bullets were a one-time cost.** Decisions 1 to 12 carry one; most say the work was built before this repo used OpenSpec changes, or that the decision is a principle. Of decisions 13 to 20, seven name a change and decision-13 is accepted but not built. `factory index --review` lists only decision-13, which is what that check is for.
3. **The similarity check repeats answered questions.** Review lists 7 "possibly related" pairs today. Every change in them already has a `Decisions:` line that leaves the decision out, so its author has answered. It is the largest group in the list.
4. **A decision with several points looks built too early.** Decision-17 and decision-18 each hold several points and name a change that builds one of them. After that, no check says the rest is open: points 1 and 4 of decision-18 are tracked only by TASK-167 and TASK-168.
5. **Recounted on 2026-12-21,** over 35 changes: 26 say `Decisions: none` and 9 name a decision. Review lists 7 possibly related pairs among its 18 candidates, and again every change in them has a `Decisions:` line.
6. **The same rule can live twice.** Decisions 4, 7, 8 and 10 are also rules in `workflow.md`, `conventions.md` or `CLAUDE.md`. That is right as long as the rule lives in the doc and the decision holds why, and what was rejected.

### Each use, and what to do with it

| Step | What the decision is for there | Verdict |
|---|---|---|
| Grilling and `factory-glossary` record one | Keeps why, and the rejected options, past the session | **Keep.** The three-part test (hard to reverse, surprising, a real trade-off) is what keeps the number low |
| Decision tasks under a map | The task holds the question; its answer is a decision only if it passes the test | **Change.** Say so: review lists a Done `decision` task with no decision as a gap, yet some are rightly settled by an edit (TASK-154) |
| Agents read decisions before working in a repo (`domain.md`) | Stops settled choices from being reopened | **Keep** |
| A proposal's `Decisions:` line | Leads a builder to the reasons | **Keep,** `none` included. It costs one line, and it is the author's answer that makes the pair check redundant (finding 3). Without it, a forgotten link and a considered "none" look the same |
| A decision's Related list names its change | Shows whether the decision is built, and by what | **Keep** |
| `no change: <why>` bullet | Tells a principle from something nobody built | **Keep.** One line, once |
| Index warns when the two sides disagree | Protects the link | **Keep.** It costs nothing when both sides are right |
| Index warns about Related entries that name nothing | Catches typos and renames | **Keep** |
| Review: accepted decision with no change | Finds accepted work nobody built | **Keep.** The most useful one |
| Review: proposal with no `Decisions:` line | Enforces writing `none` | **Keep,** with the line above |
| Review: possibly related pairs | Suggests missing links | **Drop** (finding 3) |
| Research status follows the decisions that cite a note | Says when a note is relied on | **Keep.** It is automatic |
| Several points in one decision | Saves a record | **Change.** One choice per decision, or one Related bullet per point saying what builds it |

### Where a choice is recorded

| What it is | Where it goes |
|---|---|
| What the product must do, checkable from outside | A spec requirement |
| How one change does it, of interest only while building or reading that change | A bullet in its proposal (What Changes) |
| A rule people or agents follow from now on | `conventions.md` or `workflow.md`; in `CLAUDE.md` when an agent needs it in every session |
| Why one option was picked over others, when it is hard to reverse and would surprise a reader | A decision. The rule or requirement it leads to still goes in its own home above, and links the decision |
| A rule that ends | A notice |

The test in one line: if nobody would ask "why on earth this way?", it is not a decision.

## Recommendation

Keep decisions and the `Decisions:` line, and make two changes:

1. **Review stops listing possibly related pairs.** Touches the `index` spec and `LinkReview.cs`. It changes a requirement, so it is an OpenSpec change.
2. **Workflow §6 gets the "where a choice is recorded" table, the one-choice rule and the note on decision tasks.** Docs only.

The first version of this review (2026-12-19) also made the `Decisions:` line optional. That is withdrawn: the case for item 1 rests on every author having written the line.

Agreed by the owner on 2026-12-21. Item 1 is TASK-172, the one slice of the change `drop-related-pairs`; item 2 is TASK-173.
