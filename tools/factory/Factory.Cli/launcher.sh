#!/bin/sh
# factory-launcher 1
# Runs the factory of the release this folder's workspace names (decision-18):
# the nearest factory.yml's toolkit:, else the newest installed. `factory install`
# writes this file and replaces it when the number above goes up; do not edit it.
set -u
home=${FACTORY_HOME:-${XDG_DATA_HOME:-$HOME/.local/share}/factory}
say() { printf 'factory: %s\n' "$*" >&2; }

# Hooks serve every repo on the machine, so they always run the newest release.
hook=
[ "${1:-}" = hook ] && hook=1

ver=
if [ -z "$hook" ]; then
  dir=$(pwd -P)
  while [ ! -f "$dir/factory.yml" ] && [ -n "$dir" ]; do dir=${dir%/*}; done
  if [ -f "$dir/factory.yml" ]; then
    ver=$(sed -n 's/^toolkit:[[:space:]]*["'\'']\{0,1\}\([^[:space:]#"'\'']*\).*/\1/p' "$dir/factory.yml" | head -n 1)
  fi
fi

if [ -n "$ver" ]; then
  case $ver in
    .* | *[!0-9A-Za-z.+-]*) say "$dir/factory.yml names a toolkit version that is not one: $ver"; exit 1 ;;
  esac
  if [ ! -x "$home/$ver/bin/factory" ]; then
    say "$dir/factory.yml names toolkit $ver, which is not installed. To install it:"
    printf '%s\n' \
      "  git clone --depth 1 --branch v$ver https://github.com/Retucex/AISoftwareFactory factory-toolkit-$ver" \
      "  sh factory-toolkit-$ver/tools/factory/bootstrap.sh" >&2
    exit 1
  fi
else
  ver=$(for d in "$home"/*/; do
    v=${d%/}
    v=${v##*/}
    case $v in (*[!0-9.]* | .*) continue ;; esac  # the ( keeps bash 3.2 (macOS sh) from ending $( here
    [ -x "$home/$v/bin/factory" ] && printf '%s\n' "$v"
  done | sort -t . -k 1,1n -k 2,2n -k 3,3n | tail -n 1)
  if [ -z "$ver" ]; then
    [ -n "$hook" ] && exit 0
    say "no toolkit release is installed in $home; install one with a toolkit checkout's tools/factory/bootstrap.sh"
    exit 1
  fi
fi
exec "$home/$ver/bin/factory" "$@"
