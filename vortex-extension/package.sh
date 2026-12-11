#!/usr/bin/env bash
# Builds the release ZIP of the Vortex extension: the contents of src/ at the archive root (Vortex requirement).
# Output: dist/game-stormforge-<version>.zip
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
VERSION="$(sed -n 's/.*"version": *"\(.*\)".*/\1/p' "$ROOT/src/info.json")"
ZIP_NAME="game-stormforge-$VERSION.zip"

node --test "$ROOT/test/"
mkdir -p "$ROOT/dist"
rm -f "$ROOT/dist/$ZIP_NAME"
(cd "$ROOT/src" && zip -q -r -X "$ROOT/dist/$ZIP_NAME" .)

echo "Built: $ROOT/dist/$ZIP_NAME"
unzip -l "$ROOT/dist/$ZIP_NAME"
