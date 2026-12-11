# index.awk: read the frontmatter of OKF docs and check it against the key
# registry in docs/conventions.md §4. POSIX awk. Called by `factory index`
# with paths relative to the workspace. Prints one line per finding or doc:
#
#   E <tab> path <tab> message
#   R <tab> order <tab> path <tab> type <tab> status <tab> title <tab> description
#
# Keep the tables in BEGIN in step with docs/conventions.md §4.

BEGIN {
  OFS = "\t"
  ntypes = split("idea question research repo system interface", typelist, " ")
  for (i = 1; i <= ntypes; i++) { is_type[typelist[i]] = 1; order[typelist[i]] = i }

  # Which types may use each key: all, any (same as all), allbutrepo, or a list.
  key_types["type"] = "all"; key_types["title"] = "all"
  key_types["description"] = "all"; key_types["status"] = "all"
  key_types["stage"] = "allbutrepo"; key_types["priority"] = "idea question"
  key_types["tags"] = "all"; key_types["repos"] = "idea research question"
  key_types["resource"] = "any"; key_types["footprint"] = "repo"
  key_types["store"] = "repo"; key_types["ai_disclosure"] = "repo"
  key_types["change"] = "any"; key_types["tasks"] = "any"
  key_types["stale_after"] = "research"; key_types["sources"] = "research"
  key_types["answer"] = "question"; key_types["team"] = "any"
  key_types["domain"] = "any"; key_types["owner"] = "interface"
  key_types["consumers"] = "interface"; key_types["kind"] = "interface"
  key_types["version"] = "interface"

  statuses["idea"] = "new exploring promoted dropped"
  statuses["research"] = "draft stable deprecated"
  statuses["question"] = "open answered moot"
  statuses["repo"] = "active archived"
  statuses["system"] = "planned live retired"
  statuses["interface"] = "planned live retired"

  values["stage"] = "ideation requirements research design build test release operate"
  values["priority"] = "high medium low"
  values["footprint"] = "none specs full"

  # The folder a type lives in; types not listed may live anywhere.
  folder["idea"] = "knowledge/ideas/"; folder["research"] = "knowledge/research/"
  folder["question"] = "knowledge/questions/"; folder["repo"] = "knowledge/repos/"
  folder["system"] = "architecture/"; folder["interface"] = "architecture/"
}

function err(msg) { print "E", path, msg }

function in_list(word, list,   n, a, i) {
  n = split(list, a, " ")
  for (i = 1; i <= n; i++) if (a[i] == word) return 1
  return 0
}

function clean(s) { gsub(/[\t\r]/, " ", s); return s }

function start(   k) {
  path = FILENAME; state = "before"; cur = ""; nkeys = 0
  for (k in val) delete val[k]
}

function finish(   i, k, t, rule, base) {
  if (path == "") return
  if (state == "before" || state == "none") { err("no frontmatter: line 1 must be ---"); return }
  if (state == "in") { err("frontmatter is never closed with ---"); return }

  base = path; sub(/.*\//, "", base)
  if (base !~ /^[a-z0-9]+(-[a-z0-9]+)*\.md$/) err("file name must be kebab-case")

  t = val["type"]
  if (t == "") err("missing type")
  else if (!(t in is_type)) { err("type must be one of: idea question research repo system interface (got " t ")"); t = "" }

  if (val["description"] == "") err("missing description")
  else if (length(val["description"]) > 120) err("description is over 120 characters")

  for (i = 1; i <= nkeys; i++) {
    k = keys[i]
    if (!(k in key_types)) { err("unknown key " k " (add it to docs/conventions.md §4 first)"); continue }
    rule = key_types[k]
    if (t != "" && rule != "all" && rule != "any" &&
        !(rule == "allbutrepo" ? t != "repo" : in_list(t, rule)))
      err("key " k " is not used on type " t)
    if ((k in values) && val[k] != "" && !in_list(val[k], values[k]))
      err(k " must be one of: " values[k] " (got " val[k] ")")
  }

  if (val["stale_after"] != "" && val["stale_after"] !~ /^[0-9][0-9][0-9][0-9]-[01][0-9]-[0-3][0-9]$/)
    err("stale_after must be a YYYY-MM-DD date")

  if (t == "") return
  if (val["status"] == "") err("missing status")
  else if (!in_list(val["status"], statuses[t]))
    err("status for " t " must be one of: " statuses[t] " (got " val["status"] ")")
  if ((t in folder) && index(path, folder[t]) != 1) err("a " t " doc belongs in " folder[t])

  print "R", order[t], path, t, clean(val["status"]), clean(val["title"]), clean(val["description"])
}

FNR == 1 { finish(); start() }

state == "before" {
  if ($0 ~ /^---[ \t\r]*$/) state = "in"
  else state = "none"
  next
}

state == "in" && /^---[ \t\r]*$/ { state = "done"; next }

state == "in" {
  line = $0; sub(/\r$/, "", line)
  if (line ~ /^[ \t]*$/ || line ~ /^[ \t]*#/) next

  if (line ~ /^[A-Za-z_][A-Za-z0-9_-]*:/) {
    k = line; sub(/:.*/, "", k)
    v = line; sub(/^[^:]*:[ \t]*/, "", v)
    if (v ~ /^["']/) {
      q = substr(v, 1, 1); v = substr(v, 2)
      if ((p = index(v, q)) > 0) v = substr(v, 1, p - 1)
    } else {
      sub(/[ \t]+#.*$/, "", v); sub(/[ \t]+$/, "", v)
    }
    blk = (v ~ /^[|>]/)
    if (blk) { err("key " k " uses a block scalar; keep frontmatter flat and on one line"); v = "" }
    if (k in val) err("duplicate key " k)
    else keys[++nkeys] = k
    val[k] = v; cur = k
    next
  }

  if (line ~ /^[ \t]/) {
    if (cur == "") { err("indented line before any key: " line); next }
    if (cur == "sources" || blk) next
    if (line ~ /^[ \t]*-[ \t]*$/ || line ~ /^[ \t]*(-[ \t]+)?[A-Za-z_][A-Za-z0-9_-]*:([ \t]|$)/)
      { err("nested map under " cur " (only sources may nest)"); next }
    if (line ~ /^[ \t]*-[ \t]/) next      # block list item
    err("cannot parse line under " cur ": " line)
    next
  }

  err("cannot parse frontmatter line: " line)
  next
}

END { finish() }
