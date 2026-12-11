#!/bin/sh
# Offline test for `factory index`. Builds throwaway workspaces from fixtures.
# Run: sh tools/factory/test-index.sh
set -u
here=$(cd "$(dirname "$0")" && pwd -P)
factory="$here/factory"
T=$(mktemp -d)
trap 'rm -rf "$T"' EXIT
pass=0 failed=0

check() { # check NAME EXPECTED_RC OUTPUT_PATTERN COMMAND...
  name=$1 want=$2 pat=$3
  shift 3
  out=$("$@" 2>&1)
  rc=$?
  if [ "$rc" = "$want" ] && { [ -z "$pat" ] || printf '%s' "$out" | grep -Eq -- "$pat"; }; then
    pass=$((pass + 1)); printf 'pass  %s\n' "$name"
  else
    failed=$((failed + 1)); printf 'FAIL  %s (rc %s, want %s; no /%s/)\n%s\n' "$name" "$rc" "$want" "$pat" "$out"
  fi
}

# doc PATH FRONTMATTER_LINES...: write a doc with that frontmatter.
doc() {
  f="$W/$1"; shift
  mkdir -p "$(dirname "$f")"
  { echo ---; printf '%s\n' "$@"; echo ---; echo; echo '## Body'; } >"$f"
}

# A valid workspace.
W="$T/good"
mkdir -p "$W/sub"
echo 'kind: personal' >"$W/factory.yml"
doc knowledge/ideas/offline-mode.md 'type: idea' 'title: Offline mode' \
  'description: "Work without a network: queue changes | sync later."' 'status: new' \
  'stage: ideation' 'priority: high' 'tags: [sync, mobile]' 'repos:' '  - billing-api'
doc knowledge/research/sync-options.md 'type: research' 'title: Sync options' \
  'description: Which sync engines fit. # trailing comment' 'status: draft' \
  'stale_after: 2027-01-01' 'sources:' '  - title: A paper' '    resource: https://example.com/x#y'
doc knowledge/repos/billing-api.md 'type: repo' 'description: The billing service.' \
  'status: active' 'footprint: none' 'store: billing-api' 'ai_disclosure:'
doc architecture/billing.md 'type: system' 'title: Billing' 'description: Takes payments.' 'status: live'

check "missing index is out of date"     1 'out of date'                    "$factory" index --check --workspace "$W"
check "index builds"                     0 '4 doc\(s\) valid; .* rebuilt'   "$factory" index --workspace "$W"
check "then it is up to date"            0 'up to date'                     "$factory" index --check --workspace "$W"
check "workspace found from a subfolder" 0 'up to date'                     sh -c "cd '$W/sub' && '$factory' index --check"
check "sections in type order"           0 'Ideas.*Research.*Repos.*Systems' sh -c "grep '^## ' '$W/knowledge/index.md' | tr '\n' ' '"
check "pipes escaped"                    0 'queue changes \\\| sync later'  cat "$W/knowledge/index.md"
check "untitled doc uses its id"         0 '\[repos/billing-api\]\(repos/billing-api.md\)' cat "$W/knowledge/index.md"
check "architecture linked from knowledge" 0 '\(\.\./architecture/billing.md\)' cat "$W/knowledge/index.md"
check "comment stripped"                 0 '\| Which sync engines fit\. \|'  cat "$W/knowledge/index.md"
cp "$W/knowledge/index.md" "$T/first.md"
"$factory" index --workspace "$W" >/dev/null
check "rebuild is byte-identical"        0 ''                               cmp "$T/first.md" "$W/knowledge/index.md"
echo '| hand edit |' >>"$W/knowledge/index.md"
check "hand edit is caught"              1 'out of date'                    "$factory" index --check --workspace "$W"

# One broken doc per rule; each must be reported, and the index left alone.
W="$T/bad"
mkdir -p "$W"
echo 'kind: personal' >"$W/factory.yml"
doc knowledge/ideas/unknown-key.md 'type: idea' 'description: x' 'status: new' 'colour: blue'
doc knowledge/ideas/no-type.md 'description: x' 'status: new'
doc knowledge/ideas/no-description.md 'type: idea' 'status: new'
doc knowledge/ideas/bad-status.md 'type: idea' 'description: x' 'status: draft'
doc knowledge/ideas/no-status.md 'type: idea' 'description: x'
doc knowledge/ideas/bad-type.md 'type: epic' 'description: x' 'status: new'
doc knowledge/ideas/wrong-type-key.md 'type: idea' 'description: x' 'status: new' 'footprint: none'
doc knowledge/repos/stage-on-repo.md 'type: repo' 'description: x' 'status: active' 'stage: build'
doc knowledge/ideas/bad-priority.md 'type: idea' 'description: x' 'status: new' 'priority: urgent'
doc knowledge/ideas/nested.md 'type: idea' 'description: x' 'status: new' 'tags:' '  colour: blue'
doc knowledge/ideas/dup.md 'type: idea' 'description: x' 'status: new' 'status: new'
doc knowledge/ideas/long.md 'type: idea' "description: $(printf '%0121d' 0)" 'status: new'
doc knowledge/ideas/folded.md 'type: idea' 'description: >' '  folded text' 'status: new'
doc knowledge/ideas/Bad_Name.md 'type: idea' 'description: x' 'status: new'
doc knowledge/ideas/misplaced.md 'type: question' 'description: x' 'status: open'
doc knowledge/research/bad-date.md 'type: research' 'description: x' 'status: draft' 'stale_after: soon'
printf '# No frontmatter\n' >"$W/knowledge/ideas/bare.md"
printf -- '---\ntype: idea\n' >"$W/knowledge/ideas/unclosed.md"

out=$("$factory" index --workspace "$W" 2>&1)
for want in \
  'unknown-key.md: unknown key colour' 'no-type.md: missing type' \
  'no-description.md: missing description' 'bad-status.md: status for idea must be' \
  'no-status.md: missing status' 'bad-type.md: type must be one of' \
  'wrong-type-key.md: key footprint is not used on type idea' \
  'stage-on-repo.md: key stage is not used on type repo' \
  'bad-priority.md: priority must be one of' 'nested.md: nested map under tags' \
  'dup.md: duplicate key status' 'long.md: description is over 120' \
  'folded.md: key description uses a block scalar' 'Bad_Name.md: file name must be kebab-case' \
  'misplaced.md: a question doc belongs in knowledge/questions/' \
  'bad-date.md: stale_after must be a YYYY-MM-DD' 'bare.md: no frontmatter' \
  'unclosed.md: frontmatter is never closed'; do
  check "reports: $want" 0 "$want" printf '%s' "$out"
done
check "invalid docs fail the run"        1 '19 problem\(s\); knowledge/index.md not changed' "$factory" index --workspace "$W"
check "index not written when invalid"   1 '' test -e "$W/knowledge/index.md"

printf '\n%s passed, %s failed\n' "$pass" "$failed"
[ "$failed" = 0 ]
