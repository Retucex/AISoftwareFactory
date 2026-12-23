---
type: research
title: How fast the factory CLI is, and where its time goes
description: Baseline times of the factory's reading commands and view, what made them faster, the targets and CI's margin.
status: stable
stage: research
tags: [benchmark, speed, cli, view]
repos: []
stale_after: 2027-06-19
tasks: [TASK-161, TASK-162]
sources:
  - title: "Primary: tools/bench/speed runs on this repo, 2026-12-19"
    resource: ../../docs/benchmarks.md
  - title: "Primary: the speed check's trial on GitHub's machines, 2026-12-19, 7 jobs (TASK-162)"
    resource: https://github.com/Retucex/AISoftwareFactory/actions/runs/50533124550
  - title: "Primary: OpenSpec's own source, dist/telemetry/index.js, in release 0.5.0"
    resource: https://github.com/Fission-AI/OpenSpec
---

## Question

How long do the factory's reading commands take, what takes the time, and how fast can they be?

## Baseline

Measured on 2026-12-19 with `tools/bench/speed` ([benchmarks](../../docs/benchmarks.md) §5): toolkit `f558ca0` (release 0.5.0's tools), native build, Intel i7-1185G7 (4 cores, 8 threads), Linux x64. Medians of 3 runs; "after" is the same day, with the improvements below. Both versions printed the same output for every command.

| What | Before | After |
|---|---|---|
| `index` | 6.96 s | 2.98 s |
| `index --review` | 11.18 s | 4.40 s |
| `links` (a task) | 3.42 s | 1.63 s |
| `next` | 35 ms | 29 ms |
| `notices` | 18 ms | 19 ms |
| `hook session-start` | 10 ms | 10 ms |
| `hook notices` | 10 ms | 10 ms |
| view: first screen | 3.29 s | 1.10 s |
| view: first item, with its links and text | 3.66 s | 1.48 s |
| view: move one row | 42 ms | 40 ms |
| view: open an item (one with six map elements, one seen before) | 856 ms, 42 ms | 436 ms, 41 ms |
| view: reload after a change | 3.77 s | 1.89 s |

`next`, `notices` and the hooks did not change; their differences are inside the spread. For the view's "open an item" the table gives the slowest and fastest run rather than a median of two different items.

## Where the time went

Nearly all of it was other tools' processes; the factory's own work is about 30 ms. Before, `index` started:

- `backlog decision view` 17 times, **one after another**: 1.9 s. `links` and the view did the same. In the view this ran on the UI thread, so the first item froze it.
- `openspec show` 15 times and `groma view` 45 times, one per map element, 8 at a time.
- `task list`, `openspec list --all` and a config read twice each.

Each `openspec` call takes 299 ms, of which 180 ms is waiting for the network: it reports the run to its makers and does not exit until the request ends (up to 1 s).

## Improvements

Each measured with the rest in place, as the time without it and with it, except the first, which is the old code with telemetry already off.

| Change | `index` | `index --review` |
|---|---|---|
| Independent reads start together, and each call is made once (`ToolReads`), with the two groma rows below | 6.12 s to 2.98 s | 9.94 s to 4.40 s |
| No OpenSpec telemetry from the calls the factory makes (`OPENSPEC_TELEMETRY=0` unless the person set it; their own `openspec` runs are untouched) | 3.33 s to 2.98 s | 4.85 s to 4.40 s |
| Many map elements are looked up in their containers' listings, not one by one (`MapElements`: 45 calls became 3) | 4.07 s to 2.92 s | 5.65 s to 4.36 s |
| Review asks a groma component for its files only, not for children it cannot have | (not used) | 7.70 s to 4.36 s |

Tried and left out: Node's on-disk compile cache (`NODE_COMPILE_CACHE`) saved about 5% of an `openspec` call.

## Decision files read directly

After those changes, about 1.35 s of `links`' 1.63 s was 17 `backlog decision view` calls, a number that grows with every decision. Backlog.md has no command that gives every decision's text: `decision list --json` and `search --json` leave the body out. The owner agreed on 2026-12-19 to read the files directly, a row in [conventions](../../docs/conventions.md) §5.2. Which decisions exist still comes from Backlog.md, and a file not in the shape it writes is read with its command, so a format change makes these commands slower, not wrong.

Measured the same day, but with the laptop **on battery**, where the unchanged old version was about 1.6 times slower than in the baseline. "Before" is `f558ca0`, run in turn with the new version; output was the same.

| What | Before, battery | After, battery |
|---|---|---|
| `index` | 9.50 s | 1.83 s |
| `index --review` | 13.78 s | 3.28 s |
| `links` | 5.52 s | 0.56 s |
| view: first screen | 5.71 s | 0.46 s |
| view: first item, with its links and text | 6.22 s | 1.02 s |
| view: open an item, slowest | 1.62 s | 0.59 s |
| view: reload after a change | 5.80 s | 0.82 s |

## Targets

Set on 2026-12-19, for the median of a run on the baseline machine and fixture, on mains power. The owner first agreed looser ones (such as `index` 1.5 s, `links` 0.5 s, view reload 2 s); once all were met they asked for lower ones, to notice a slowdown early. The bench checks them and fails on a miss ([benchmarks](../../docs/benchmarks.md) §5).

| What | Measured at `821a074` | Slowest run | Target |
|---|---|---|---|
| `index` | 1.06 s | 1.08 s | 1.3 s |
| `index --review` | 2.06 s | 2.10 s | 2.6 s |
| `links` | 324 ms | 328 ms | 400 ms |
| `next` | 23 ms | 27 ms | 40 ms |
| `notices` | 14 ms | 15 ms | 25 ms |
| `hook session-start`, `hook notices` | 8 ms, 9 ms | 10 ms | 15 ms |
| view: first screen | 267 ms | 268 ms | 350 ms |
| view: first item, with its links and text | 633 ms | 640 ms | 800 ms |
| view: move one row | 42 ms | 79 ms | 60 ms |
| view: open an item | 241 ms | 438 ms | 300 ms |
| view: reload after a change | 661 ms | 663 ms | 800 ms |

Two more runs after the bench learned to rest between heavy runs met every target: `index` 1.06 and 1.07 s, `index --review` 2.01 s twice, `links` 304 and 293 ms. Without the rests, `index --review` and `links` came out up to 1.6 times slower in some runs, because the processor had used up its short burst of top speed. The tables above this section were measured without rests, so their absolute times may be high; old and new took turns, so the comparison holds.

The commands under 50 ms get more room, since a few milliseconds of noise is a large share of them.

What is left in `index` is mostly `openspec show`, once per spec.

## The check in CI and its margin

CI times the CLI in the background of each push that changes it, against a fixed reference version on the same machine ([benchmarks](../../docs/benchmarks.md) §5, TASK-162). To set the margin, six jobs on 2026-12-19 timed one version (`bbacd33`) against a second build of itself, 3 runs of each command and 15 of those under 100 ms. The jobs got three kinds of processor, and their absolute times differed by up to 1.9 times, which is why the targets above cannot be used there.

| What | Reference median, over the jobs | Largest difference between the two medians |
|---|---|---|
| `index` | 1.67 to 2.36 s | 4% |
| `index --review` | 3.42 to 5.05 s | 3% |
| `links` | 495 to 702 ms | 5% |
| `next` | 26 to 44 ms | 7% (3 ms) |
| `notices` | 16 to 30 ms | 11% (2 ms) |
| `hook session-start`, `hook notices` | 11 to 20 ms | 6% (1 ms) |
| view: first screen | 475 to 635 ms | 7% |
| view: first item | 859 ms to 1.13 s | 2% |
| view: move one row | 39 to 40 ms | 1% |
| view: open an item | 218 to 256 ms | 8% |
| view: reload after a change | 759 to 958 ms | 5% |

So the margin is **15% and 5 ms**, and a median must pass both: about twice the largest difference seen. The trial ran with 25%; none of the six fails at 15% either. A seventh job had a deliberate slowdown, 500 ms in `links` and 12 ms in the hooks: the check failed and named exactly `links`, `hook session-start` and `hook notices` (+72%, +71%, +61%).

The view's "open an item" is the weakest measure: its median lies between a slow item and one seen before, so a slowdown of the slow one alone shows at about half its size.

The first trial also showed that the fixture was not fixed: its clone had this repo's later `main`, and Backlog.md reads other branches, so later tasks showed up in it. It now holds only the pinned commit. `index` and `index --review` took the same time as before on battery (1.82 and 3.24 s), so the baseline and targets stand.

**The reference version**, each time it moved and why ([rule](../../docs/benchmarks.md) §5):

| Date | Reference | Why | Other commands since the last one |
|---|---|---|---|
| 2026-12-19 | `bbacd33` | the first: all of TASK-161's improvements are in it | (none) |
| 2026-12-23 | `6a19183` | `next` is 40% faster (TASK-188), so the gain is kept; `bbacd33` also no longer builds, since its YamlDotNet 18.1.1 has a known vulnerability | each within 4% (speed run 51255137138) |
