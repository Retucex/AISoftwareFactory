#!/bin/sh
# End-to-end test for tools/factory. Installs the real pinned tools into a
# throwaway HOME (needs network, node, npm, git). Run: sh tools/factory/test.sh
set -u
here=$(cd "$(dirname "$0")" && pwd -P)
factory="$here/factory"
T=$(mktemp -d)
trap 'rm -rf "$T"' EXIT
export HOME="$T/home" XDG_DATA_HOME= XDG_CONFIG_HOME= OPENSPEC_TELEMETRY=0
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
check "planned command says so"          1 'not built yet'             "$factory" footprint
check "init before install fails"        1 'backlog is not installed'  "$factory" init "$T/early"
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

L="$HOME/.config/factory/workspaces"
N="$T/new-ws"
check "init creates a workspace"         0 'default workspace on this'  "$factory" init "$N"
check "init sets a task prefix"          0 '^task_prefix: "nw"'         grep '^task_prefix' "$N/backlog/config.yml"
check "release ships docs and templates" 0 'workspace'                  ls "$REL/toolkit/docs/conventions.md" "$REL/toolkit/templates"
check "CLAUDE.md points at the release"  0 "$REL/toolkit/docs/"         cat "$N/CLAUDE.md"
check "CLAUDE.md is the workspace one"    0 '^own rules$'                sh -c "grep -q 'outward-facing actions.*(pushing' '$N/CLAUDE.md' && ! grep -q 'straight to .main' '$N/CLAUDE.md' && echo 'own rules'"
check "init writes the layout"          0 'kind: personal'             sh -c "cd '$N' && ls knowledge/repos/.gitkeep targets/.gitkeep GLOSSARY.md CLAUDE.md knowledge/index.md >/dev/null && cat factory.yml"
check "init records CLAUDE.md for refresh" 0 'Every rendered file is current' "$factory" refresh --check --workspace "$N"
check "init lists it once"               0 "^$N\$"                      cat "$L"
check "new workspace passes doctor"      0 'All good'                   "$factory" doctor --check --workspace "$N"
check "new workspace passes index"       0 'up to date'                 "$factory" index --check --workspace "$N"
before=$(cd "$N" && find . -path ./.git -prune -o -type f -exec cksum {} + | sort)
check "init on a workspace only lists"   0 'nothing in it changes'      "$factory" init "$N"
after=$(cd "$N" && find . -path ./.git -prune -o -type f -exec cksum {} + | sort)
check "and changes no file"              0 '^same$'                     sh -c "[ '$(printf %s "$before" | cksum)' = '$(printf %s "$after" | cksum)' ] && echo same"
check "and is not listed twice"          0 '^1$'                        sh -c "grep -cFx '$N' '$L'"
check "second workspace is not default"  0 "default workspace stays $N" "$factory" init --kind team --prefix tw "$T/team-ws"
check "team workspace is its own store"  0 'path: \.'                   sh -c "ls '$T/team-ws/openspec/specs' '$T/team-ws/.openspec-store/store.yaml' '$T/team-ws/architecture' >/dev/null && cat '$T/team-ws/factory.yml'"
"$REL/bin/openspec" store unregister team-ws >/dev/null 2>&1
check "doctor registers the team store"  0 'team-ws registered'         "$factory" doctor --yes --workspace "$T/team-ws"
mkdir -p "$T/busy" && : >"$T/busy/file"
check "init refuses a non-empty folder"  1 'not empty'                  "$factory" init "$T/busy"
check "init refuses a reserved prefix"   1 'reserved'                   "$factory" init --prefix doc "$T/x-ws"

printf 'kind: solo\ntoolkit: 0.0.0-other\n' >"$W/factory.yml"
check "bad kind reported"                1 "kind must be"              "$factory" doctor --check --workspace "$W"
check "toolkit mismatch reported"        1 'wants toolkit 0.0.0-other' "$factory" doctor --check --workspace "$W"

# The binary: a local build is marked; bootstrap downloads the release's and checks it (TASK-38).
B="$REL/toolkit/tools/factory/.build/factory"
check "doctor marks a local build"       0 'local build; sha256 not'    sh -c "cd '$HOME' && '$REL/bin/factory' doctor --check"
check "bootstrap installs the release's" 0 'sha256 matches the lockfile' sh "$here/bootstrap.sh" --skip-optional
check "doctor checks its sha256"         0 'binary .*sha256 matches'    sh -c "cd '$HOME' && '$REL/bin/factory' doctor --check"
printf 'x' >>"$B"
check "doctor reports a changed binary"  1 'does not match the lockfile' sh -c "cd '$HOME' && '$REL/bin/factory' doctor --check"
C="$T/bad-lock"
mkdir -p "$C/tools/factory"
cp "$here/../../factory.lock.yml" "$C/" && cp "$here/factory" "$here/bootstrap.sh" "$C/tools/factory/"
sed -i.bak 's/^\(    sha256: \).*/\10000000000000000000000000000000000000000000000000000000000000000/' "$C/factory.lock.yml"
check "bootstrap refuses a bad download" 1 'refusing the download'      sh "$C/tools/factory/bootstrap.sh"

printf '\n%s passed, %s failed\n' "$pass" "$failed"
[ "$failed" = 0 ]
