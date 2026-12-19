---
name: factory-landscape
description: Rebuild the team or org view in architecture/ from the registered repos' groma maps.
disable-model-invocation: true
---

# Factory Landscape

Rebuild the landscape: one `system` doc in `architecture/` for each system in the registered repos' groma maps, saying what it uses and what uses it. The maps are the only source of relationships. Every write goes in the workspace; what a product repo needs is named for the person to do.

Work in the factory workspace: the folder with `factory.yml`, or the one the session's start context names. The landscape is for `kind: team` and `org`; at `personal`, ask whether the person wants one before going on.

## 1. Find the maps

List `knowledge/repos/*.md` with each one's `status` and `footprint`. For each `active` repo, the map's folder is:

- `none`: `targets/<repo>/` in the workspace, which needs no checkout.
- `specs` or `full`: the repo's checkout on this machine. `${XDG_CONFIG_HOME:-~/.config}/factory/checkouts` has one tab-separated line per repo: workspace, repo, path. Use it when the path exists and its `origin` is the repo doc's `resource`.

In that folder run `groma view --plain --max-count 1000`. It changes nothing and reads the map as last scanned. **Skip** a repo you cannot read, and keep the reason and its fix for the answer:

| What you see | Fix |
|---|---|
| no checkout line, path gone, or another origin | `factory map <path to its checkout>`, once it is cloned |
| `Groma is not initialized here` | `factory map <repo>` |
| no system listed (`No component found!`) | the map is empty: `factory map <repo>`, and its scanner warnings |

Done when every active repo is either read or skipped with a reason.

## 2. Collect the relationships

Systems are the rows under `Systems`; a row ending in `draft` is planned. Get each one's description from `groma view <system-id> --plain --max-count 1`, its `description:` line.

Take every row under `Relationships` (`source -> target | description | technology`, then `draft` if planned) into one list for the whole landscape, with the repo whose map states it. A skipped repo that has docs from an earlier run adds the rows those docs' blocks credit to its map, so its relationships survive.

Then settle each end listed under `External systems`. Compare its title and ID with the titles and IDs of the systems read, the titles of the docs in `architecture/`, and the registered repos' names, ignoring case, spaces and hyphens:

- **Equal to one:** it is that system. Link its doc, or the repo doc while it has no system doc.
- **Settled by a person:** text outside the block of the doc that uses it says what it is. Follow that.
- **Near** (a shared distinctive word, or an equal name on several systems): a guess. The row stays unlinked, with a callout.
- **Otherwise:** external, unlinked.

Actors stay as rows, unlinked, marked `(actor)`.

## 3. Write the docs

The doc for a system is the one whose block opens with its element, `groma:<repo>/<system-id>`. With none, take over a `system` doc someone wrote by hand for it (same `resource` or title), adding the block at its end. Otherwise create `architecture/<repo>.md`, or `architecture/<repo>-<system-id>.md` when the map has several systems or the name is taken:

```markdown
---
type: system
title: Web Shop
description: Storefront where customers browse and order.
resource: https://example.com/acme/web-shop.git
status: live
---

<!-- landscape:begin groma:web-shop/web-shop -->
**Web Shop:** Storefront where customers browse and order.

From the groma map of [web-shop](../knowledge/repos/web-shop.md). `/factory-landscape` rewrites this block; write outside it.

### Uses

| System | For | How | Map |
|---|---|---|---|
| [Orders API](orders-api.md) | Reads orders | HTTP/JSON | web-shop |
| Reports service (external) | Sends statistics | HTTP | web-shop |

> [!question] Guess
> `Reports service` may be [reports](../knowledge/repos/reports.md). Say which below this block, or rename it in web-shop's map.

### Used by

| System | For | How | Map |
|---|---|---|---|
| Customer (actor) | Orders goods | Browser | web-shop |
<!-- landscape:end -->
```

- **Frontmatter:** `resource` is the repo doc's; `team` and `domain` too, where it has them. `status` is `planned` for a draft system, else `live`. Quote a value that holds `: ` or ` #`.
- **The block's first line** is the map's title and description as they are, or `No description in its map.` The frontmatter `description` is the same text, cut at the last whole word that fits in 120 characters.
- **Tables:** each relationship is a row in both ends' docs, once when two maps state it in the same words (`Map` then names both). A linked system goes by its doc's `title`, any other by its title in the map. Sort rows by system, then `For`. Add `(planned)` after a draft's `For`, and leave `How` empty when the map gives none. A table with no rows is the line `None in the maps read.`

When the doc exists, replace only what is between its markers. Update `title` or `description` only where it still equals what the old block gave: a value that differs is the person's. Keep dates and counts out of the block, so that a run on unchanged maps writes the same bytes.

A doc whose element is in no map you read stays as it is; unless its repo was skipped, it goes in the answer as a candidate for `status: retired`.

## 4. Check

Run `factory index --workspace <workspace>` and fix what it reports about `architecture/`; its Systems table in `knowledge/index.md` is the landscape's index. Read `git diff` in the workspace: in docs that existed, the only changes are inside blocks, plus a `title` or `description` that followed its map.

You are done when the index passes, every system read has a doc, and every row in a block traces to a relationship row of the map it names. Tell the person:

- the systems written, and what changed since the last run;
- each repo skipped, with its reason and fix;
- each guess to settle;
- maps that say little: no description, or no relationships. Relationships to systems outside a repo are added in its map by curating it (`groma agent-instructions relationships`), and that goes through the repo's team;
- relationships between two registered systems that no `interface` doc in `architecture/` covers (`owner` the used system, `consumers` the other), as contracts to write down;
- docs to retire;
- that the landscape is as fresh as the maps: `factory map` rescans them.

Then name the files to commit in the workspace.
