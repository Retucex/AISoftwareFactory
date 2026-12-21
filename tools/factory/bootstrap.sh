#!/bin/sh
# bootstrap.sh [install options]: first install on a machine without the .NET SDK.
# Picks this machine's platform, downloads the factory binary the lockfile names,
# refuses it unless its sha256 matches, then runs `factory install` with it.
# Run from a toolkit checkout, e.g. one cloned at a release tag:
#
#   git clone --depth 1 --branch v<version> <toolkit repo> factory-toolkit
#   sh factory-toolkit/tools/factory/bootstrap.sh
#
# Needs only what a release needs: node, npm and git (curl or wget if present,
# else node downloads). Linux and macOS; on Windows run bootstrap.ps1.
# With the .NET SDK, a local build stands in: dotnet publish, then factory install.
set -u
here=$(cd "$(dirname "$0")" && pwd -P)
lock="$here/../../factory.lock.yml"
die() { printf 'bootstrap: %s\n' "$*" >&2; exit 1; }
[ -f "$lock" ] || die "lockfile not found: $lock"

# This machine's platform, spelled as in the lockfile's binaries section.
case $(uname -s) in
  Linux) os=linux ;;
  Darwin) os=osx ;;
  MINGW* | MSYS* | CYGWIN*) die "on Windows, run bootstrap.ps1 in PowerShell: powershell -ExecutionPolicy Bypass -File tools/factory/bootstrap.ps1" ;;
  *) die "unsupported system: $(uname -s)" ;;
esac
case $(uname -m) in
  x86_64 | amd64) arch=x64 ;;
  aarch64 | arm64) arch=arm64 ;;
  *) die "unsupported CPU: $(uname -m)" ;;
esac
# A shell under Rosetta says x86_64 on an Apple silicon Mac; the machine is still arm64.
if [ $os = osx ] && [ "$(sysctl -n hw.optional.arm64 2>/dev/null)" = 1 ]; then arch=arm64; fi
if [ $os = linux ] && ldd --version 2>&1 | grep -qi musl; then
  die "musl libc (e.g. Alpine) is not supported; the factory binary needs glibc 2.28 or newer"
fi
platform=$os-$arch

# url and sha256 of this platform's item in the binaries section.
command -v node >/dev/null 2>&1 || die "node is not on PATH; a release needs node, npm and git"
read -r url sha <<EOF
$(node -e '
  const [lock, want] = process.argv.slice(1);
  let inBin = false, item = null;
  const done = () => { if (item && item.platform === want) { console.log(item.url, item.sha256); process.exit(0); } };
  for (let line of require("fs").readFileSync(lock, "utf8").split(/\r?\n/)) {
    line = line.replace(/[ \t]+#.*$/, "");
    if (/^[^ \t-]/.test(line)) { if (inBin) break; inBin = /^binaries:/.test(line); continue; }
    if (!inBin) continue;
    const m = /^[ \t]*(- )?([\w-]+):[ \t]*(.*)$/.exec(line);
    if (!m) continue;
    if (m[1]) { done(); item = {}; }
    if (item) item[m[2]] = m[3];
  }
  done();' "$lock" "$platform")
EOF
[ -n "${url:-}" ] && [ -n "${sha:-}" ] || die "the lockfile lists no factory binary for $platform"

tmp=$(mktemp -d) || die "cannot make a temporary folder"
trap 'rm -rf "$tmp"' EXIT
bin="$tmp/factory"

printf 'Downloading the factory binary for %s\n  %s\n' "$platform" "$url"
if command -v curl >/dev/null 2>&1; then
  curl -fsSL --retry 3 -o "$bin" "$url"
elif command -v wget >/dev/null 2>&1; then
  wget -q -O "$bin" "$url"
elif command -v node >/dev/null 2>&1; then
  node -e '
    const [url, out] = process.argv.slice(1);
    fetch(url).then(async r => {
      if (!r.ok) throw new Error(`HTTP ${r.status}`);
      require("fs").writeFileSync(out, Buffer.from(await r.arrayBuffer()));
    }).catch(e => { console.error(e.message); process.exit(1); });' "$url" "$bin"
else
  false
fi || die "download failed: $url"

if command -v sha256sum >/dev/null 2>&1; then got=$(sha256sum "$bin" | cut -d' ' -f1)
else got=$(shasum -a 256 "$bin" | cut -d' ' -f1); fi
[ "$got" = "$sha" ] || die "refusing the download: its sha256 is $got, the lockfile says $sha"
printf '  ok    sha256 %s\n' "$sha"
chmod +x "$bin"

FACTORY_BIN=$bin FACTORY_TOOLKIT_DIR=$(cd "$here/../.." && pwd -P) "$bin" install "$@"
