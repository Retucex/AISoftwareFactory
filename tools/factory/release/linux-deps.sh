#!/bin/sh
# Prepare an AlmaLinux 8 container (glibc 2.28) to build and test the factory
# binary. Building on the oldest glibc we support keeps the binary running there
# (docs/distribution.md §1). Used by .github/workflows/release.yml and for local
# checks:  docker run --rm -v "$PWD:/src" -w /src almalinux:8 sh -c \
#            'sh tools/factory/release/linux-deps.sh && sh tools/factory/release/build.sh linux-x64'
set -eu
dnf install -y -q clang binutils zlib-devel libicu findutils tar gzip git curl which >/dev/null
# node and npm: the install tests run a stub npm written in node.
dnf module install -y -q nodejs:22/common >/dev/null
if ! command -v dotnet >/dev/null 2>&1; then
  curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
  bash /tmp/dotnet-install.sh --channel "${DOTNET_CHANNEL:-11.0}" --install-dir /usr/share/dotnet >/dev/null
  ln -sf /usr/share/dotnet/dotnet /usr/local/bin/dotnet
fi
dotnet --version
