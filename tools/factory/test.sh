#!/bin/sh
# End-to-end test for tools/factory. Installs the real pinned tools into a
# throwaway HOME (needs network, node, npm, git). Run: sh tools/factory/test.sh
set -u
here=$(cd "$(dirname "$0")" && pwd -P)
factory="$here/factory"
T=$(mktemp -d)
trap 'rm -rf "$T"' EXIT
export HOME="$T/home" XDG_DATA_HOME= OPENSPEC_TELEMETRY=0
mkdir -p "$HOME"
REL="$HOME/.local/share/factory/$("$factory" version)"
pass=0 failed=0

check() { # check NAME EXPECTED_RC OUTPUT_PATTERN COMMAND...
  name=$1 want=$2 pat=$3
  shift 3
  out=$("$@" 2>&1)
  rc=$?
  if [ "$rc" = "$want" ] && printf '%s' "$out" | grep -Eq -- "$pat"; then
    pass=$((pass + 1)); printf 'pass  %s\n' "$name"
  else
    failed=$((failed + 1)); printf 'FAIL  %s (rc %s, want %s; no /%s/)\n%s\n' "$name" "$rc" "$want" "$pat" "$out"
  fi
}

W="$T/ws"
mkdir -p "$W/sub"
printf 'kind: team\ntoolkit: %s\nstores:\n  - id: app-a\n    path: targets/app-a\n' "$("$factory" version)" >"$W/factory.yml"

check "doctor before install fails"      1 'FAIL  backlog .* missing'   "$factory" doctor --check --workspace "$W"
check "unknown command is a usage error" 2 'factory install'           "$factory" frobnicate
check "planned command says so"          1 'not built yet'             "$factory" init
check "install"                          0 'ok    mattpocock-skills'   "$factory" install
check "install again is a no-op"         0 'backlog .* already'        "$factory" install
check "env puts the release on PATH"     0 "PATH=\"$REL/bin:"          "$factory" env
check "installed factory runs"           0 '^[0-9]+\.[0-9]+'           "$REL/bin/factory" version

mkdir -p "$W/targets/app-a"
"$REL/bin/openspec" store setup app-a --path "$W/targets/app-a" --no-init-git >/dev/null 2>&1
"$REL/bin/openspec" store unregister app-a >/dev/null 2>&1
check "unregistered store found from a subfolder" 1 'app-a not registered' sh -c "cd '$W/sub' && '$factory' doctor --check"
check "doctor --yes registers it"        0 'app-a registered'          "$factory" doctor --yes --workspace "$W"
check "doctor is then clean"             0 'All good'                  "$factory" doctor --check --workspace "$W"

printf 'kind: solo\ntoolkit: 0.0.0-other\n' >"$W/factory.yml"
check "bad kind reported"                1 "kind must be"              "$factory" doctor --check --workspace "$W"
check "toolkit mismatch reported"        1 'wants toolkit 0.0.0-other' "$factory" doctor --check --workspace "$W"

printf '\n%s passed, %s failed\n' "$pass" "$failed"
[ "$failed" = 0 ]
