#!/usr/bin/env bash
# Builds the release ZIP of Pull Build Materials.
# Needs a game folder with the BepInEx pack installed and started once (interop assemblies); set STORMFORGE_DIR if it
# is not found automatically.
# Output: dist/PullBuildMaterials-<version>.zip (extract into the game folder, next to Stormforge.exe)
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
STAGE="$ROOT/build/package"
DIST="$ROOT/dist"

VERSION="$(sed -n 's/.*PluginVersion = "\(.*\)";.*/\1/p' "$ROOT/src/Plugin.cs")"
CSPROJ_VERSION="$(sed -n 's/.*<Version>\(.*\)<\/Version>.*/\1/p' "$ROOT/PullBuildMaterials.csproj")"
if [ "$VERSION" != "$CSPROJ_VERSION" ]; then
    echo "Version mismatch: src/Plugin.cs=$VERSION, PullBuildMaterials.csproj=$CSPROJ_VERSION" >&2
    exit 1
fi
ZIP_NAME="PullBuildMaterials-$VERSION.zip"

dotnet build "$ROOT/PullBuildMaterials.csproj" -c Release -nologo -v quiet -p:DeployPlugin=false \
    ${STORMFORGE_DIR:+-p:StormforgeDir="$STORMFORGE_DIR"}

rm -rf "$STAGE"
PLUGIN_DIR="$STAGE/BepInEx/plugins/PullBuildMaterials"
mkdir -p "$PLUGIN_DIR"
cp "$ROOT/bin/Release/PullBuildMaterials.dll" "$PLUGIN_DIR/"
sed "s/{VERSION}/$VERSION/g" "$ROOT/package/README.txt" | sed 's/$/\r/' > "$PLUGIN_DIR/README.txt"
sed 's/$/\r/' "$ROOT/../LICENSE" > "$PLUGIN_DIR/LICENSE.txt"

mkdir -p "$DIST"
rm -f "$DIST/$ZIP_NAME"
(cd "$STAGE" && zip -q -r -X "$DIST/$ZIP_NAME" .)

echo "Built: $DIST/$ZIP_NAME"
unzip -l "$DIST/$ZIP_NAME"
sha256sum "$DIST/$ZIP_NAME"
