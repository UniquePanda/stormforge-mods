Mod Settings Menu {VERSION}
==================

Change the settings of your installed BepInEx mods in the game. Adds a "Mod Settings" entry below "Settings" in the
main menu and in the pause menu, with one tab per mod. Works with any mod that uses the normal BepInEx configuration.
Changes apply immediately and are saved to the config file of the mod. Some mods need a restart for some settings.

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
   The mod ends up in BepInEx/plugins/ModSettingsMenu/.
3. Start the game. BepInEx/LogOutput.log contains "Mod Settings Menu {VERSION} loaded".

Uninstallation
--------------
Delete the folder BepInEx/plugins/ModSettingsMenu/ (and optionally
BepInEx/config/uniquepanda.stormforge.modsettingsmenu.cfg).

Nexus Mods page:
https://www.nexusmods.com/stormforge/mods/5

Source and issue tracker:
https://github.com/UniquePanda/stormforge-mods

License: MIT (LICENSE.txt)
