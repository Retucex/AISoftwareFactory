#!/bin/sh
# write-lock.sh VERSION URL_BASE DIR: set the toolkit version in factory.lock.yml
# and replace its binaries section with one item per factory-* file in DIR:
# platform, url (URL_BASE/<file>) and sha256. Run from the toolkit root.
set -eu
version=$1 base=$2 dir=$3
lock=factory.lock.yml
tmp=$lock.tmp

if command -v sha256sum >/dev/null 2>&1; then sha() { sha256sum "$1" | cut -d' ' -f1; }
else sha() { shasum -a 256 "$1" | cut -d' ' -f1; }; fi

# Keep everything but the toolkit value and any old binaries section.
# The binaries section runs from its key to the next top-level key, which stays.
sed -e "s/^toolkit:[ \t]*[^ \t#]*/toolkit: $version/" \
  -e '/^binaries:/,/^[^ \t#]/{/^[^ \t#]/!d;/^binaries:/d;}' "$lock" |
  sed -e :a -e '/^\n*$/{$d;N;ba' -e '}' >"$tmp"

{
  printf '\nbinaries:              # the factory CLI, one native AOT binary per platform (decision-6)\n'
  for f in "$dir"/factory-*; do
    file=$(basename "$f")
    platform=${file#factory-}; platform=${platform%.exe}
    printf '  - platform: %s\n    url: %s/%s\n    sha256: %s\n' "$platform" "$base" "$file" "$(sha "$f")"
  done
} >>"$tmp"
mv "$tmp" "$lock"
