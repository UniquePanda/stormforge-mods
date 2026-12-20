Advanced Station Timers {VERSION}
=============================

Shows the total remaining processing time and the total fuel time in the dialogs of processing stations
(e.g. Smelter, Kiln, Loom, Leather Rack).
This mod never changes game state. It only shows the time information.

Requirements
------------
- BepInEx Pack for Stormforge
  https://www.nexusmods.com/stormforge/mods/1
  https://github.com/UniquePanda/stormforge-bepinex-pack

Installation
------------
1. Install the BepInEx Pack for Stormforge and start the game once.
2. Extract the whole archive into the Stormforge game folder, next to Stormforge.exe.
   (Steam: right-click Stormforge > Manage > Browse local files)
   The mod ends up in BepInEx/plugins/AdvancedStationTimers/.
3. Start the game. BepInEx/LogOutput.log contains "Advanced Station Timers {VERSION} loaded".

Uninstallation
--------------
Delete the folder BepInEx/plugins/AdvancedStationTimers/ (and optionally
BepInEx/config/uniquepanda.stormforge.advancedstationtimers.cfg).

Configuration
-------------
BepInEx/config/uniquepanda.stormforge.advancedstationtimers.cfg (created on the first start):
- General.Enabled (true): Enable the mod.
- General.ShowProcessingTotal (true): Show the total time until all queued input items are processed.
- General.ShowFuelTotal (true): Show the total burn time of all loaded fuel.
- General.WarnLowFuel (true): Color the fuel total when the fuel runs out before all queued items are processed.
- Display.LowFuelColor (#FF8C40): Color of the fuel total when the fuel is not enough.
  Only relevant if General.WarnLowFuel is enabled.

Nexus Mods page:
https://www.nexusmods.com/stormforge/mods/3

Source and issue tracker:
https://github.com/UniquePanda/stormforge-mods

License: MIT (LICENSE.txt)
