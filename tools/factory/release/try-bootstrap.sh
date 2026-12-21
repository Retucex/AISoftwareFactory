#!/bin/sh
# try-bootstrap.sh RID [DIST]: install the binary build.sh put in DIST (default
# dist/) with this OS's bootstrap, as a person will once it is released, and run
# doctor. A local server stands in for the release's downloads, and the lockfile is
# changed for the run only. Installs into a throwaway home. Needs network, for the
# npm packages and skills. Run from the toolkit root, on a machine of that RID.
# Used by .github/workflows/release.yml.
set -eu
rid=$1 dist=${2:-dist}
tmp=$(mktemp -d)
cp factory.lock.yml "$tmp/lock"
server=
cleanup() {
  [ -z "$server" ] || kill "$server" 2>/dev/null || true
  cp "$tmp/lock" factory.lock.yml
  rm -rf "$tmp" 2>/dev/null || true
}
trap cleanup EXIT

node -e '
  const [dir, port] = process.argv.slice(1), fs = require("fs"), path = require("path");
  const s = require("http").createServer((q, r) => fs.createReadStream(path.join(dir, path.basename(q.url))).on("error", () => r.writeHead(404).end()).pipe(r));
  s.listen(0, "127.0.0.1", () => fs.writeFileSync(port, String(s.address().port)));' "$dist" "$tmp/port" &
server=$!
n=0
until [ -s "$tmp/port" ]; do n=$((n + 1)); [ $n -le 30 ] || { echo "the server did not start" >&2; exit 1; }; sleep 1; done

version=$(sed -n 's/^toolkit:[[:space:]]*\([^[:space:]#]*\).*/\1/p' factory.lock.yml)
sh tools/factory/release/write-lock.sh "$version" "http://127.0.0.1:$(cat "$tmp/port")" "$dist"
cp factory.lock.yml "$tmp/good"

mkdir "$tmp/home"
export HOME="$tmp/home"
unset XDG_DATA_HOME XDG_CONFIG_HOME FACTORY_BIN FACTORY_TOOLKIT_DIR FACTORY_RELEASE 2>/dev/null || true
case $rid in
  # .NET takes the home folder from Windows, not from HOME.
  win-*) FACTORY_HOME=$(cygpath -w "$HOME")\\factory; export FACTORY_HOME
         bootstrap() { powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/factory/bootstrap.ps1 "$@"; } ;;
  *) export FACTORY_HOME="$HOME/.local/share/factory"
     bootstrap() { sh tools/factory/bootstrap.sh "$@"; } ;;
esac

echo "== a binary with another sha256 is refused"
sed 's/^\(    sha256: \).*/\10000/' "$tmp/good" >factory.lock.yml
if bootstrap >"$tmp/out" 2>&1; then cat "$tmp/out"; echo "a wrong sha256 was accepted" >&2; exit 1; fi
grep -q 'refusing the download' "$tmp/out" || { cat "$tmp/out"; exit 1; }
[ ! -e "$HOME/.local/share/factory" ] && [ ! -e "$HOME/factory" ] || { echo "a refused download installed something" >&2; exit 1; }

echo "== bootstrap"
cp "$tmp/good" factory.lock.yml
bootstrap

echo "== doctor, with the environment install says to use"
case $rid in
  win-*)
    cat >"$tmp/check.ps1" <<'PS'
$ErrorActionPreference = 'Stop'
& (Join-Path $env:FACTORY_HOME "$($args[0])\bin\factory.cmd") env --shell pwsh | Invoke-Expression
Set-Location $HOME
factory doctor --check
if ($LASTEXITCODE -ne 0) { exit 1 }
foreach ($tool in 'backlog', 'openspec') { & $tool --version; if ($LASTEXITCODE -ne 0) { exit 1 } }
PS
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$tmp/check.ps1")" "$version" ;;
  *)
    eval "$("$FACTORY_HOME/$version/bin/factory" env)"
    (cd "$HOME" && factory doctor --check && backlog --version && openspec --version)   # groma is optional, and has no Intel Mac build ;;
esac >"$tmp/doctor" 2>&1 || { cat "$tmp/doctor"; exit 1; }
cat "$tmp/doctor"
grep -q "factory binary $rid (sha256 matches)" "$tmp/doctor"
