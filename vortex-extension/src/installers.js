// Installer logic for Stormforge archives. Pure functions (no Vortex API), so they can be tested with node:test.
// Archive entries reach installers with path.sep separators, but some extraction backends produce "/"; every helper
// accepts both.
const path = require('path');

const { GAME_ID, MODTYPE_BEPINEX_INJECTOR, MODTYPE_BEPINEX_ROOT, MODTYPE_BEPINEX_PLUGIN } = require('./common');

const SEP_RE = /[\\/]/;

const isDir = (file) => file.endsWith('/') || file.endsWith('\\');
const segmentsOf = (file) => file.split(SEP_RE).filter((s) => s.length > 0);
const dataFiles = (files) => files.filter((f) => !isDir(f));
const lower = (s) => s.toLowerCase();

/** Readme/license style files. Dropped when they would land outside a mod's own folder. */
const DOC_EXTENSIONS = new Set(['.md', '.txt', '.pdf', '.url', '.html', '.png', '.jpg', '.jpeg', '.gif', '.webp']);
const DOC_NAMES = /^(license|licence|copying|notice|readme|changelog|changes|authors|credits)(\.(md|txt|rst))?$/i;
const isDoc = (file) => {
  const base = path.basename(file.replace(/[\\/]+$/, ''));
  return DOC_EXTENSIONS.has(lower(path.extname(base))) || DOC_NAMES.test(base);
};

const unsupported = () => Promise.resolve({ supported: false, requiredFiles: [] });
const supported = () => Promise.resolve({ supported: true, requiredFiles: [] });

const copy = (source, destSegments) => ({ type: 'copy', source, destination: destSegments.join(path.sep) });

// ---------------------------------------------------------------------------------------------------------------------
// 1. The BepInEx Pack for Stormforge (or any BepInEx 6 IL2CPP build): doorstop proxy winhttp.dll next to
//    BepInEx/core/BepInEx.Unity.IL2CPP.dll. Everything in that folder is deployed to the game root as is, including
//    the pack's preconfigured BepInEx.cfg and its modded-notice plugin. Same mod type as modtype-bepinex's injector
//    installer, so its download/update logic keeps working.
// ---------------------------------------------------------------------------------------------------------------------

const LOADER_CORE = ['bepinex', 'core', 'bepinex.unity.il2cpp.dll'];
const DOORSTOP_PROXY = 'winhttp.dll';
const PACK_NAME = 'BepInEx Pack for Stormforge';

/** Number of path segments before "BepInEx/core/BepInEx.Unity.IL2CPP.dll", or -1 if the file isn't that DLL. */
function loaderPrefixLength(file) {
  const segs = segmentsOf(file).map(lower);
  const start = segs.length - LOADER_CORE.length;
  return start >= 0 && LOADER_CORE.every((s, i) => segs[start + i] === s) ? start : -1;
}

/** Common folder of the loader (path segments before BepInEx/), or undefined if the archive is no BepInEx pack. */
function packPrefix(files) {
  const data = dataFiles(files);
  const core = data.find((f) => loaderPrefixLength(f) !== -1);
  if (core === undefined) {
    return undefined;
  }
  const prefix = segmentsOf(core).slice(0, loaderPrefixLength(core)).map(lower);
  const hasProxy = data.some((f) => {
    const segs = segmentsOf(f).map(lower);
    return segs.length === prefix.length + 1 && segs[segs.length - 1] === DOORSTOP_PROXY
      && prefix.every((p, i) => segs[i] === p);
  });
  return hasProxy ? prefix : undefined;
}

function testBepInExPack(files, gameId) {
  return gameId === GAME_ID && packPrefix(files) !== undefined ? supported() : unsupported();
}

function installBepInExPack(files) {
  const prefix = packPrefix(files);
  const instructions = [];
  for (const file of dataFiles(files)) {
    const segs = segmentsOf(file);
    if (segs.length > prefix.length && prefix.every((p, i) => lower(segs[i]) === p)) {
      instructions.push(copy(file, segs.slice(prefix.length)));
    }
  }
  instructions.push({ type: 'setmodtype', value: MODTYPE_BEPINEX_INJECTOR });
  instructions.push({ type: 'attribute', key: 'customFileName', value: PACK_NAME });
  return Promise.resolve({ instructions });
}

// ---------------------------------------------------------------------------------------------------------------------
// 2. Mods packed relative to the game root (BepInEx/plugins/..., BepInEx/config/...), the layout of the Stormforge
//    mods on Nexus. modtype-bepinex only recognises archives that start at plugins/, config/ or patchers/; without
//    this installer its bepinex-plugin mod type (matches any .dll) would deploy them to BepInEx/plugins/BepInEx/...
//    Strips everything up to and including the "BepInEx" folder and deploys to <game>/BepInEx.
// ---------------------------------------------------------------------------------------------------------------------

const bepinexIndex = (file) => segmentsOf(file).findIndex((s) => lower(s) === 'bepinex');

/** True if the file lies inside a BepInEx folder (not the folder itself). */
const insideBepInEx = (file) => {
  const idx = bepinexIndex(file);
  return idx !== -1 && idx < segmentsOf(file).length - 1;
};

function testBepInExAnchored(files, gameId) {
  if (gameId !== GAME_ID) {
    return unsupported();
  }
  const data = dataFiles(files);
  // Docs next to the BepInEx folder are fine (they are dropped); any other file outside it (an .exe, a doorstop
  // proxy) means this is not a plain BepInEx mod, so leave it to other installers.
  const inside = data.filter(insideBepInEx);
  const outside = data.filter((f) => !insideBepInEx(f));
  return inside.length > 0 && outside.every(isDoc) ? supported() : unsupported();
}

function installBepInExAnchored(files) {
  const instructions = dataFiles(files)
    .filter(insideBepInEx)
    .map((file) => copy(file, segmentsOf(file).slice(bepinexIndex(file) + 1)));
  instructions.push({ type: 'setmodtype', value: MODTYPE_BEPINEX_ROOT });
  return Promise.resolve({ instructions });
}

// ---------------------------------------------------------------------------------------------------------------------
// 3. Bare plugin DLLs, at the archive root or in one mod folder (MyMod.dll or MyMod/MyMod.dll + files).
//    Deployed to <game>/BepInEx/plugins, keeping the mod folder.
// ---------------------------------------------------------------------------------------------------------------------

const isDll = (file) => lower(path.extname(file)) === '.dll';

function testLoosePlugin(files, gameId) {
  if (gameId !== GAME_ID) {
    return unsupported();
  }
  const data = dataFiles(files);
  const dlls = data.filter(isDll);
  if (dlls.length === 0 || data.some((f) => bepinexIndex(f) !== -1)) {
    return unsupported();
  }
  // A doorstop proxy or an executable means a loader or a tool, not a plugin.
  const foreign = data.some((f) => lower(path.basename(f)) === DOORSTOP_PROXY || lower(path.extname(f)) === '.exe');
  return foreign ? unsupported() : supported();
}

function installLoosePlugin(files) {
  const data = dataFiles(files);
  // Strip a single wrapper folder that contains everything (archive "MyMod-1.0/MyMod/MyMod.dll" -> "MyMod/MyMod.dll").
  let segsList = data.map(segmentsOf);
  while (segsList.every((s) => s.length > 2 && s[0] === segsList[0][0])) {
    segsList = segsList.map((s) => s.slice(1));
  }
  const instructions = [];
  data.forEach((file, i) => {
    const segs = segsList[i];
    // Docs at the archive root would land directly in BepInEx/plugins and conflict between mods.
    if (segs.length === 1 && isDoc(file)) {
      return;
    }
    instructions.push(copy(file, segs));
  });
  instructions.push({ type: 'setmodtype', value: MODTYPE_BEPINEX_PLUGIN });
  return Promise.resolve({ instructions });
}

module.exports = {
  isDoc,
  testBepInExPack,
  installBepInExPack,
  testBepInExAnchored,
  installBepInExAnchored,
  testLoosePlugin,
  installLoosePlugin,
  PACK_NAME,
};
