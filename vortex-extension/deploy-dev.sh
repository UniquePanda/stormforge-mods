#!/usr/bin/env bash
# Copies the extension into Vortex's user extension folder (%APPDATA%\Vortex\plugins\game-stormforge) for testing.
# Run from WSL; restart Vortex afterwards. Set VORTEX_PLUGINS to use another folder.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
if [ -z "${VORTEX_PLUGINS:-}" ]; then
    APPDATA_WIN="$(cmd.exe /c 'echo %APPDATA%' 2>/dev/null | tr -d '\r')"
    VORTEX_PLUGINS="$(wslpath "$APPDATA_WIN")/Vortex/plugins"
fi
TARGET="$VORTEX_PLUGINS/game-stormforge"

node --test "$ROOT/test/"
rm -rf "$TARGET"
mkdir -p "$TARGET"
cp -r "$ROOT/src/." "$TARGET/"
echo "Deployed to $TARGET (restart Vortex)"
