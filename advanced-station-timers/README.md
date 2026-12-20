# Advanced Station Timers

AI disclaimer: Claude Code is used in developing this mod. See section **AI Usage** below.

A [BepInEx 6](https://github.com/BepInEx/BepInEx) (IL2CPP) mod for [Stormforge](https://store.steampowered.com/app/2826790/) that shows the total remaining time in the dialogs of processing stations.

- Shows the total time until all items in the input slot are processed, in brackets below the time of the current item.
- Shows the total burn time of all loaded fuel, in brackets below the time of the fuel currently burning.
  - The fuel total is colored orange when the fuel runs out before all items are processed.
- Works for all stations that process an input item over time, with or without fuel (e.g. Smelter, Kiln, Loom, Leather Rack).
- This mod never changes game state. It only shows the time information.

## Requirements

- Stormforge
- BepInEx Pack for Stormforge ([Nexus Mods](https://www.nexusmods.com/stormforge/mods/1), [GitHub](https://github.com/UniquePanda/stormforge-bepinex-pack))

## Installation

1. Install the BepInEx Pack for Stormforge and start the game once.
2. Download `AdvancedStationTimers-<version>.zip` from [Nexus Mods](https://www.nexusmods.com/stormforge/mods/3)
   or the [GitHub releases](https://github.com/UniquePanda/stormforge-mods/releases)
   and extract it into the game folder, next to `Stormforge.exe`.
   The DLL ends up in `BepInEx/plugins/AdvancedStationTimers/`.
3. Start the game. `BepInEx/LogOutput.log` should contain `Advanced Station Timers <version> loaded`.

To uninstall, delete the folder `BepInEx/plugins/AdvancedStationTimers/`
(and optionally `BepInEx/config/uniquepanda.stormforge.advancedstationtimers.cfg`).

## Configuration

`BepInEx/config/uniquepanda.stormforge.advancedstationtimers.cfg` (created on the first start):

| Section | Setting | Default | Description |
|---|---|---|---|
| General | `Enabled` | `true` | Enable the mod. |
| General | `ShowProcessingTotal` | `true` | Show the total time until all queued input items are processed. |
| General | `ShowFuelTotal` | `true` | Show the total burn time of all loaded fuel. |
| General | `WarnLowFuel` | `true` | Color the fuel total when the fuel runs out before all queued items are processed. |
| Display | `LowFuelColor` | `#FF8C40` | Color of the fuel total when the fuel is not enough (HTML color). Only relevant if `WarnLowFuel` is enabled. |
| Debug | `DiagnosticLogging` | `false` | Log station internals every few seconds while a station dialog is open (for development). |

## Known limitations

- Crafting queues (e.g. at workbenches) are not supported, only stations that process an input item over time.
- The processing total assumes that the station keeps running, even if there is not enough fuel.
- Co-op is untested.

## Building

Requirements: .NET SDK 6 or newer, and a Stormforge game folder with the BepInEx pack installed and started once
(the build references `BepInEx/core` and the generated `BepInEx/interop` assemblies).

```bash
dotnet build -c Release                                   # builds and copies the DLL to BepInEx/plugins/AdvancedStationTimers/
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
