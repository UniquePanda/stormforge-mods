Pull Build Materials {VERSION}
==========================

Adds a "Pull materials" button below the Build button of the build menu. It moves the materials of the selected
building piece from the chests around you (the same chests the game builds from) into your inventory.
Every click pulls the materials for one more piece, Shift+click for 10 pieces. Shortcut: P while the build menu is open.
This mod moves items, but only through the game's normal item transfer, so the game checks every transfer as usual.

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
   The mod ends up in BepInEx/plugins/PullBuildMaterials/.
3. Start the game. BepInEx/LogOutput.log contains "Pull Build Materials {VERSION} loaded".

Uninstallation
--------------
Delete the folder BepInEx/plugins/PullBuildMaterials/ (and optionally
BepInEx/config/uniquepanda.stormforge.pullbuildmaterials.cfg).

Configuration
-------------
BepInEx/config/uniquepanda.stormforge.pullbuildmaterials.cfg (created on the first start):
- General.Enabled (true): Enable the mod.
- General.PullKey (P): Shortcut for the button, only while the build menu is open.
  Key names of Unity's Input System (e.g. P, O, F1); None disables the shortcut.
- General.BulkMultiplier (10): Number of building pieces to pull materials for when Shift is held (1 to 100).
- Display.ShowToasts (true): Show a short message with the result after pulling.
- Display.ButtonLabel (empty): Text of the button. Empty: automatic, in the game's language.

Nexus Mods page:
https://www.nexusmods.com/stormforge/mods/4

Source and issue tracker:
https://github.com/UniquePanda/stormforge-mods

License: MIT (LICENSE.txt)
