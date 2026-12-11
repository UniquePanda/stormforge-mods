# Minimap Distances

AI disclaimer: Claude Code is used in developing this mod. See section **AI Usage** below.

A [BepInEx 6](https://github.com/BepInEx/BepInEx) (IL2CPP) mod for [Stormforge](https://store.steampowered.com/app/2826790/) that shows the distance to your waypoint and pings on the minimap.

- Adds a label with the distance in meters/kilometers to every ping and waypoint.
  - Optionally adds that label to every icon in the minimap.
- If the icon is inside the visible area of the minimap, the label sits above the icon.
- When the icon is outside the visible area of the minimap, the label sits next to the icon on the minimap border.
  - Only for waypoints and pings; other icons are not placed on the minimap border by the game.
- This mod never changes game state. It only shows the distance information.

## Requirements

- Stormforge
- BepInEx Pack for Stormforge ([Nexus Mods](https://www.nexusmods.com/stormforge/mods/1), [GitHub](https://github.com/UniquePanda/stormforge-bepinex-pack))

## Installation

1. Install the BepInEx Pack for Stormforge and start the game once.
2. Download `MinimapDistances-<version>.zip` from [Nexus Mods](https://www.nexusmods.com/stormforge/mods/2)
   or the [GitHub releases](https://github.com/UniquePanda/stormforge-mods/releases)
   and extract it into the game folder, next to `Stormforge.exe`.
   The DLL ends up in `BepInEx/plugins/MinimapDistances/`.
3. Start the game. `BepInEx/LogOutput.log` should contain `Minimap Distances <version> loaded`.

To uninstall, delete the folder `BepInEx/plugins/MinimapDistances/`
(and optionally `BepInEx/config/uniquepanda.stormforge.minimapdistances.cfg`).

## Configuration

`BepInEx/config/uniquepanda.stormforge.minimapdistances.cfg` (created on the first start):

| Section | Setting | Default | Description |
|---|---|---|---|
| General | `Enabled` | `true` | Show distance labels on the minimap. |
| General | `OnlyPingsAndWaypoints` | `true` | Only label the active waypoint and pings. If `false` labels are shown for every visible minimap icon. |
| General | `HorizontalOnly` | `true` | Ignore height differences. Note: Waypoints and pings have no height and are always measured horizontally. |
| Display | `FontSize` | `13` | Font size of the labels (applies after a restart). |
| Debug | `DiagnosticLogging` | `false` | Log minimap internals every few seconds (for development). |

## Known limitations

- Co-op is untested (waypoints and pings of other players might not show the distance correctly or no distance at all).

## Building

Requirements: .NET SDK 6 or newer, and a Stormforge game folder with the BepInEx pack installed and started once
(the build references `BepInEx/core` and the generated `BepInEx/interop` assemblies).

```bash
dotnet build -c Release                                   # builds and copies the DLL to BepInEx/plugins/MinimapDistances/
dotnet build -c Release -p:StormforgeDir=/path/to/Stormforge
dotnet build -c Release -p:DeployPlugin=false             # build only
./package.sh                                              # release ZIP in dist/
```

## AI Usage
I (UniquePanda) heavily rely on Claude Code when creating mods in my free time.
I'm a professional software developer in my day job. There I read every line the AI writes.
For fun and free-time projects, I accept AI-written code that "just works" without necessarily reviewing everything to the last detail.
I still look at the code and steer the AI in the desired direction, but I don't apply the same standards I use for my professional work.

## License

MIT, see [LICENSE](../LICENSE).
