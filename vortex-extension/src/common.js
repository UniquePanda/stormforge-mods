/** Nexus Mods domain (nexusmods.com/stormforge), also used as the Vortex game id. */
const GAME_ID = 'stormforge';
const GAME_NAME = 'Stormforge';
const STEAMAPP_ID = '2826790';
const EXECUTABLE = 'Stormforge.exe';

/** Numeric Nexus Mods game id of the stormforge domain (the Nexus GraphQL API needs it instead of the domain). */
const NEXUS_GAME_ID = 11468;

/**
 * BepInEx Pack for Stormforge (nexusmods.com/stormforge/mods/1): BepInEx 6 IL2CPP with the fixes Stormforge needs.
 * Stock BepInEx (what Vortex would download otherwise) crashes the game. The newest MAIN file is looked up when the
 * pack is downloaded (pack.js); the fallback is only used when Nexus Mods can't be reached.
 */
const BEPINEX_PACK = {
  modId: 1,
  fallbackFileId: 1,
  fallbackVersion: '1.0.0',
  fallbackArchiveName: 'BepInExPack_Stormforge-1.0.0.zip',
};

/** Mod types registered by Vortex's bundled modtype-bepinex extension once the game is added to it. */
const MODTYPE_BEPINEX_INJECTOR = 'bepinex-injector'; // deploys to the game root, marks "the" BepInEx installation
const MODTYPE_BEPINEX_ROOT = 'bepinex-root'; // deploys to <game>/BepInEx
const MODTYPE_BEPINEX_PLUGIN = 'bepinex-plugin'; // deploys to <game>/BepInEx/plugins

/**
 * Installer priorities: Vortex tries lower numbers first and the first installer that accepts an archive wins.
 * modtype-bepinex uses 10 (stock BepInEx packs, archives with plugins/config/patchers at the root), FOMOD 10/20,
 * the fallback installer 1000. The pack installer runs before modtype-bepinex's injector installer, which would
 * replace the pack's BepInEx.cfg with a generated one (without the Unity base library pin BepInEx fails to start).
 * The mod installers run after FOMOD but before 25, the slot most community game extensions use.
 */
const PRIORITY = {
  bepinexPack: 5,
  bepinexAnchored: 22,
  loosePlugin: 23,
};

module.exports = {
  GAME_ID,
  GAME_NAME,
  STEAMAPP_ID,
  EXECUTABLE,
  NEXUS_GAME_ID,
  BEPINEX_PACK,
  MODTYPE_BEPINEX_INJECTOR,
  MODTYPE_BEPINEX_ROOT,
  MODTYPE_BEPINEX_PLUGIN,
  PRIORITY,
};
