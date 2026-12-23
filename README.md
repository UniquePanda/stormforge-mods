# Stormforge Mods

BepInEx 6 (IL2CPP) code mods for [Stormforge](https://store.steampowered.com/app/2826790/).

| Mod | Description | Status |
|---|---|---|
| [vortex-extension](vortex-extension/) | Vortex support for Stormforge: installs the BepInEx Pack for Stormforge and BepInEx mods | 1.0.0 |
| [minimap-distances](minimap-distances/) | Shows the distance to waypoints and pings on the minimap | 1.0.0 |
| [advanced-station-timers](advanced-station-timers/) | Shows the total remaining processing and fuel time in station dialogs | 1.0.0 |
| [pull-build-materials](pull-build-materials/) | Adds a "Pull materials" button to the build menu that moves the materials from nearby chests into the inventory | 1.0.0 |
| [mod-settings-menu](mod-settings-menu/) | Adds a "Mod Settings" entry to the main and pause menu to change the settings of all installed mods in the game | 1.0.0 |

## Shared code

[shared/](shared/) contains helper code used by several mods (UI cloning, component lookup, toasts, game language).
It is compiled into each mod's own DLL, so the mods do not depend on each other at runtime.

## Requirements

BepInEx 6 bleeding edge does not run on Stormforge out of the box (Unity 6000.3).
All mods here need the BepInEx Pack for Stormforge, which contains the required fixes:
[Nexus Mods](https://www.nexusmods.com/stormforge/mods/1), [GitHub](https://github.com/UniquePanda/stormforge-bepinex-pack).
