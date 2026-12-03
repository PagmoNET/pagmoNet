#!/usr/bin/env bash
# Build and install the pinned SWIG from the official source tarball (checksum verified).
#
#   scripts/install-swig.sh <prefix> [version]
#
# The version defaults to scripts/swig-version.txt; the expected SHA-256 comes from
# scripts/swig-checksums.txt. Requires a C++ compiler, make and the PCRE2 development files
# (apt: libpcre2-dev, brew: pcre2). Distro packages are NOT used: apt ships a much older SWIG
# than the generated bindings are produced and tested with.
set -euo pipefail

PREFIX="${1:?usage: install-swig.sh <prefix> [version]}"
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
VERSION="${2:-$(tr -d '[:space:]' < "$HERE/swig-version.txt")}"
TARBALL="swig-${VERSION}.tar.gz"
URL="https://downloads.sourceforge.net/project/swig/swig/swig-${VERSION}/${TARBALL}"

EXPECTED="$(awk -v f="$TARBALL" '$2 == f { print $1 }' "$HERE/swig-checksums.txt")"
if [ -z "$EXPECTED" ]; then
  echo "install-swig: no checksum for $TARBALL in swig-checksums.txt" >&2
  exit 1
fi

if [ -x "$PREFIX/bin/swig" ] && "$PREFIX/bin/swig" -version | grep -qF "SWIG Version ${VERSION}"; then
  echo "install-swig: SWIG ${VERSION} already installed in $PREFIX"
  exit 0
fi

if ! command -v pcre2-config >/dev/null 2>&1; then
  echo "install-swig: PCRE2 development files are required (apt: libpcre2-dev, brew: pcre2)" >&2
  exit 1
fi

WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

echo "install-swig: downloading $URL"
curl -fsSL --retry 3 --retry-delay 5 -o "$WORK/$TARBALL" "$URL"

if command -v sha256sum >/dev/null 2>&1; then
  ACTUAL="$(sha256sum "$WORK/$TARBALL" | awk '{ print $1 }')"
else
  ACTUAL="$(shasum -a 256 "$WORK/$TARBALL" | awk '{ print $1 }')"
fi
if [ "$ACTUAL" != "$EXPECTED" ]; then
  echo "install-swig: checksum mismatch for $TARBALL" >&2
  echo "  expected $EXPECTED" >&2
  echo "  actual   $ACTUAL" >&2
  exit 1
fi

tar -xzf "$WORK/$TARBALL" -C "$WORK"
cd "$WORK/swig-${VERSION}"
# --without-alllang: we only need the code generator, not the per-language example/test builds.
./configure --prefix="$PREFIX" --without-alllang
make -j"$(getconf _NPROCESSORS_ONLN 2>/dev/null || echo 2)"
make install

"$PREFIX/bin/swig" -version | grep -F "SWIG Version"
