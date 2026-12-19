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

## What is left

The machine's processors are now busy the whole time, so more overlap gains nothing. Of `links`' 1.63 s, about 1.35 s is the 17 `backlog decision view` calls (0.2 to 0.34 s of CPU each), and it grows with every decision. Backlog.md has no command that gives every decision's text: `decision list --json` and `search --json` leave the body out. With the decisions taken out of the fixture, `links` took 0.28 s and `index` 1.06 s.

Two ways to get there:

1. **Read the decision files directly**: a new row in [conventions](../../docs/conventions.md) §5.2, like the one `factory next` has for tasks. A change to Backlog.md's file format would then reach `links`, `index` and the view too.
2. **Ask Backlog.md upstream** for the body in `decision list --json`. No exception, but no date either.

## Recommendation

Take the first, and retire it if the second lands.

> [!question] Guess
> Targets, not yet agreed with the owner (TASK-161 AC 3), on this machine and fixture. Session-start commands (`next`, `notices`, hooks): 50 ms, met. View: first screen 1.5 s, move one row 100 ms, open an item 500 ms, reload 2 s, all met. `links` 0.5 s and `index` 1.5 s: met only by reading decision files directly. `index --review` 5 s: met; it is run now and then.
