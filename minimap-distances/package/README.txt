Minimap Distances {VERSION}
========================

Shows the distance to your waypoint and pings (and optionally every icon) on the minimap.
This mod never changes game state. It only shows the distance information.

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
   The mod ends up in BepInEx/plugins/MinimapDistances/.
3. Start the game. BepInEx/LogOutput.log contains "Minimap Distances {VERSION} loaded".

Uninstallation
--------------
Delete the folder BepInEx/plugins/MinimapDistances/ (and optionally
BepInEx/config/uniquepanda.stormforge.minimapdistances.cfg).

Configuration
-------------
BepInEx/config/uniquepanda.stormforge.minimapdistances.cfg (created on the first start):
- General.Enabled (true): Show distance labels on the minimap.
- General.OnlyPingsAndWaypoints (true): If false, every visible minimap icon is labeled.
- General.HorizontalOnly (true): Ignore height differences.
- Display.FontSize (13): Label font size, applies after a restart.

Nexus Mods page:
https://www.nexusmods.com/stormforge/mods/2

Source and issue tracker:
https://github.com/UniquePanda/stormforge-mods

License: MIT (LICENSE.txt)
