// Vortex game extension for Stormforge: game discovery (Steam), the BepInEx Pack for Stormforge as BepInEx
// installation (instead of stock BepInEx, which crashes the game) and installers for BepInEx mods.
const path = require('path');

const {
  GAME_ID, GAME_NAME, STEAMAPP_ID, EXECUTABLE, BEPINEX_PACK, PRIORITY,
} = require('./common');
const installers = require('./installers');
const { resolvePackFile } = require('./pack');

// Vortex provides this module at runtime (older Vortex versions under the name "vortex-api" only).
function vortexApi() {
  try {
    return require('vortex-api');
  } catch {
    return require('@nexusmods/vortex-api');
  }
}

/** Folders the BepInEx mod types deploy into. Vortex doesn't create them by itself. */
const BEPINEX_DIRS = [
  path.join('BepInEx', 'plugins'),
  path.join('BepInEx', 'config'),
  path.join('BepInEx', 'patchers'),
];

async function setup(discovery) {
  const { fs } = vortexApi();
  for (const dir of BEPINEX_DIRS) {
    await fs.ensureDirWritableAsync(path.join(discovery.path, dir));
  }
}

function registerWithBepInEx(context) {
  const addGame = context.api.ext?.bepinexAddGame;
  if (addGame === undefined) {
    return; // unreachable in practice because of requireExtension('modtype-bepinex')
  }
  const { log } = vortexApi();
  addGame({
    gameId: GAME_ID,
    autoDownloadBepInEx: true,
    architecture: 'x64',
    unityBuild: 'unityil2cpp',
    // Also called on every update check of the installed pack (a different fileId triggers the update).
    customPackDownloader: async () => {
      const pack = await resolvePackFile((reason) =>
        log('warn', 'BepInEx pack lookup failed, using the built-in file id', { reason, fileId: BEPINEX_PACK.fallbackFileId }));
      return {
        gameId: GAME_ID,
        domainId: GAME_ID,
        modId: BEPINEX_PACK.modId,
        fileId: pack.fileId,
        version: pack.version,
        architecture: 'x64',
        archiveName: pack.archiveName,
        allowAutoInstall: true,
      };
    },
  });
}

function main(context) {
  context.requireExtension('modtype-bepinex');

  context.registerGame({
    id: GAME_ID,
    name: GAME_NAME,
    mergeMods: true,
    // Remove empty folders left behind by removed mods (each mod ships its own plugin folder).
    requiresCleanup: true,
    logo: 'gameart.png',
    executable: () => EXECUTABLE,
    requiredFiles: [EXECUTABLE, 'GameAssembly.dll'],
    // Target for archives no installer claims: the game root (Stormforge mods are packed relative to it).
    queryModPath: () => '.',
    queryArgs: { steam: [{ id: STEAMAPP_ID }] },
    setup,
    environment: { SteamAPPId: STEAMAPP_ID },
    details: {
      steamAppId: +STEAMAPP_ID,
      nexusPageId: GAME_ID,
    },
  });

  context.registerInstaller(`${GAME_ID}-bepinex-pack`, PRIORITY.bepinexPack,
    installers.testBepInExPack, installers.installBepInExPack);
  context.registerInstaller(`${GAME_ID}-bepinex-anchored`, PRIORITY.bepinexAnchored,
    installers.testBepInExAnchored, installers.installBepInExAnchored);
  context.registerInstaller(`${GAME_ID}-loose-plugin`, PRIORITY.loosePlugin,
    installers.testLoosePlugin, installers.installLoosePlugin);

  context.once(() => registerWithBepInEx(context));

  return true;
}

module.exports = { default: main };
