#!/bin/sh
# build.sh RID [OUT]: test the factory CLI, publish its native AOT binary for
# RID into OUT (default dist/), and smoke-test it when this machine can run it.
# Run from the toolkit root. Used by .github/workflows/release.yml.
set -eu
rid=$1 out=${2:-dist}
case $rid in win-*) exe=factory.exe ;; *) exe=factory ;; esac
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

dotnet test --nologo -v q --logger "console;verbosity=normal"
dotnet publish tools/factory/Factory.Cli -c Release -r "$rid" -o "$out/$rid" -nologo
name="factory-$rid"; case $rid in win-*) name="$name.exe" ;; esac
mv "$out/$rid/$exe" "$out/$name"
rm -rf "${out:?}/$rid"

# Smoke test and the end-to-end tests against the AOT binary, when it runs here.
if v=$("$out/$name" version 2>/dev/null); then
  [ "$v" = "$(sed -n 's/^toolkit:[ \t]*\([^ \t#]*\).*/\1/p' factory.lock.yml)" ] || { echo "version mismatch: $v" >&2; exit 1; }
  FACTORY_BIN="$PWD/$out/$name" dotnet test --nologo -v q --logger "console;verbosity=normal"
  echo "ran $name: $v"
else
  echo "built $name (cannot run it on this machine)"
fi
case $rid in linux-*)
  # The newest glibc symbol it needs must be no newer than the floor in distribution.md.
  need=$(objdump -T "$out/$name" | sed -n 's/.*GLIBC_\([0-9.]*\).*/\1/p' | sort -t. -k1,1n -k2,2n -u | tail -n 1)
  echo "needs glibc $need"
  [ "$(printf '%s\n2.28\n' "$need" | sort -t. -k1,1n -k2,2n | tail -n 1)" = 2.28 ] || { echo "glibc $need is newer than 2.28" >&2; exit 1; }
esac
