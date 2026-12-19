---
type: research
title: How fast the factory CLI is, and where its time goes
description: Baseline times of the factory's reading commands and view, what made them faster, and proposed targets.
status: draft
stage: research
tags: [benchmark, speed, cli, view]
repos: []
stale_after: 2027-06-19
tasks: [TASK-161]
sources:
  - title: "Primary: tools/bench/speed runs on this repo, 2026-12-19"
    resource: ../../docs/benchmarks.md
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

Agreed with the owner on 2026-12-19, for the baseline machine and fixture on mains power. Not yet measured there with the decision files read directly (TASK-161 AC 3).

| What | Target | On battery |
|---|---|---|
| `next`, `notices`, hooks | 50 ms | 53 to 55 ms, 36 ms, 20 to 23 ms |
| `links` | 0.5 s | 0.56 to 0.59 s |
| `index` | 1.5 s | 1.80 to 1.83 s |
| `index --review` | 5 s | 3.3 s |
| view: first screen | 1.5 s | 0.46 s |
| view: move one row | 100 ms | 45 to 50 ms |
| view: open an item | 0.5 s | 0.31 to 0.34 s median, 0.63 s slowest |
| view: reload after a change | 2 s | 0.83 s |

> [!question] Guess
> All of them are met on mains power: `next` was 29 ms there, and the others that miss on battery miss by less than the 1.6 times battery costs. Confirm with one run of the bench, plugged in.

What is left in `index` is mostly `openspec show`, once per spec.
