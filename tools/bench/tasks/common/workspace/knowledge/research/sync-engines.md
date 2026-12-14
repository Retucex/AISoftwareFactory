---
type: research
title: Sync engines for offline notes
description: Automerge, Yjs and ElectricSQL compared for offline notes on two devices; recommends Automerge.
status: stable
stage: research
tags: [sync, offline]
repos: [widget]
stale_after: 2027-06-01
sources:
  - title: Automerge documentation
    resource: https://automerge.org/docs/
---

## Question

Which sync engine should the notes app use so that notes can be edited offline on two devices and merged later without losing edits?

## Findings

### Candidates

| Engine | Model | Offline edits | Merge | Size (min+gz) | Licence |
|---|---|---|---|---|---|
| Automerge 3 | CRDT document | yes | automatic, per field and per character | 180 kB (wasm) | MIT |
| Yjs | CRDT shared types | yes | automatic, per character | 30 kB | MIT |
| ElectricSQL | Postgres sync | read-only offline | server wins | 60 kB client | Apache-2.0 |

### Automerge

Automerge keeps the whole history of a document as a compact columnar log. Each device applies its own changes locally and exchanges changes with peers when it reconnects; two devices that edited the same note offline converge to the same text. Its JSON-like data model fits notes that have a title, a body and tags. The wasm build is large, which matters for the first page load but not for the desktop app. The history can be compacted.

### Yjs

Yjs is small and fast, with mature editor bindings (ProseMirror, CodeMirror, Monaco). Its data model is a set of shared types rather than one document, which makes the tags and metadata awkward to model. It needs a provider for persistence and transport; the y-indexeddb provider covers offline storage.

### ElectricSQL

ElectricSQL syncs Postgres tables to the client. Offline writes are not supported in the version reviewed, so two devices editing offline is out of reach. It would suit a read-mostly dashboard, not notes.

### Measurements

Merging two offline sessions of 2,000 edits each on one note took 41 ms with Automerge and 9 ms with Yjs on a 2022 laptop. Both are well under the 100 ms budget. Storage after 10,000 edits: Automerge 220 kB, Yjs 160 kB.

## Recommendation

Use **Automerge** for offline notes: one document per note models title, body and tags directly, and offline edits on two devices merge without loss. Yjs is the fallback if bundle size becomes the constraint. How a merged result is shown to the person when both devices changed the same sentence is not decided: see the open question on conflict display.
