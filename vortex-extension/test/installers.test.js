const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');

const installers = require('../src/installers');
const { newestMainFile, resolvePackFile, FALLBACK_PACK } = require('../src/pack');

const GAME = 'stormforge';

/** File list of a real release archive (unzip -Z1 output), with Windows separators like Vortex passes them. */
const fixture = (name) => fs.readFileSync(path.join(__dirname, 'fixtures', name), 'utf8')
  .split('\n').filter((l) => l.length > 0).map((l) => l.replace(/\//g, '\\'));

const PACK = fixture('bepinex-pack-1.0.0.txt');
const MINIMAP = fixture('minimap-distances-1.0.0.txt');

const isSupported = async (testFn, files, gameId = GAME) => (await testFn(files, gameId)).supported;
const copies = (result) => result.instructions.filter((i) => i.type === 'copy');
const modType = (result) => result.instructions.find((i) => i.type === 'setmodtype')?.value;
const destinations = (result) => copies(result).map((i) => i.destination.replace(/\\/g, '/')).sort();

/** Which of our installers claims an archive, in priority order (like Vortex). */
async function claimedBy(files, gameId = GAME) {
  if (await isSupported(installers.testBepInExPack, files, gameId)) return 'pack';
  if (await isSupported(installers.testBepInExAnchored, files, gameId)) return 'anchored';
  if (await isSupported(installers.testLoosePlugin, files, gameId)) return 'loose';
  return undefined;
}

test('other games are never claimed', async () => {
  assert.equal(await claimedBy(PACK, 'other-game'), undefined);
  assert.equal(await claimedBy(MINIMAP, 'other-game'), undefined);
  assert.equal(await claimedBy(['MyMod.dll'], 'other-game'), undefined);
});

test('BepInEx pack: claimed by the pack installer, everything deployed to the game root', async () => {
  assert.equal(await claimedBy(PACK), 'pack');
  const result = await installers.installBepInExPack(PACK);
  assert.equal(modType(result), 'bepinex-injector');
  const dest = destinations(result);
  assert.equal(dest.length, PACK.filter((f) => !f.endsWith('\\')).length);
  for (const f of ['winhttp.dll', 'doorstop_config.ini', 'BepInEx/config/BepInEx.cfg',
    'BepInEx/core/Il2CppInterop.Runtime.dll',
    'BepInEx/plugins/BepInExPack_Stormforge/BepInExPack_Stormforge.ModdedNotice.dll',
    'BepInExPack_Stormforge/README.txt']) {
    assert.ok(dest.includes(f), `missing ${f}`);
  }
});

test('BepInEx pack inside a wrapper folder: the wrapper is stripped', async () => {
  const wrapped = PACK.map((f) => `BepInExPack_Stormforge-1.0.0\\${f}`);
  assert.equal(await claimedBy(wrapped), 'pack');
  const dest = destinations(await installers.installBepInExPack(wrapped));
  assert.ok(dest.includes('winhttp.dll'));
  assert.ok(dest.includes('BepInEx/core/BepInEx.Unity.IL2CPP.dll'));
});

test('BepInEx core without doorstop proxy is no pack', async () => {
  const noProxy = PACK.filter((f) => f !== 'winhttp.dll');
  assert.equal(await isSupported(installers.testBepInExPack, noProxy), false);
});

test('Minimap Distances: claimed by the anchored installer, deployed below BepInEx/', async () => {
  assert.equal(await claimedBy(MINIMAP), 'anchored');
  const result = await installers.installBepInExAnchored(MINIMAP);
  assert.equal(modType(result), 'bepinex-root');
  assert.deepEqual(destinations(result), [
    'plugins/MinimapDistances/LICENSE.txt',
    'plugins/MinimapDistances/MinimapDistances.dll',
    'plugins/MinimapDistances/README.txt',
  ]);
});

test('anchored: wrapper folder, config files and docs next to BepInEx/', async () => {
  const files = ['MyMod-1.2\\', 'MyMod-1.2\\README.md', 'MyMod-1.2\\BepInEx\\', 'MyMod-1.2\\BepInEx\\plugins\\MyMod.dll',
    'MyMod-1.2\\BepInEx\\config\\my.mod.cfg'];
  assert.equal(await claimedBy(files), 'anchored');
  assert.deepEqual(destinations(await installers.installBepInExAnchored(files)),
    ['config/my.mod.cfg', 'plugins/MyMod.dll']);
});

test('anchored: an executable next to BepInEx/ is left to other installers', async () => {
  const files = ['BepInEx\\plugins\\MyMod.dll', 'Tool.exe'];
  assert.equal(await isSupported(installers.testBepInExAnchored, files), false);
});

test('loose plugin: DLL at the archive root, root docs dropped', async () => {
  const files = ['MyMod.dll', 'README.md'];
  assert.equal(await claimedBy(files), 'loose');
  const result = await installers.installLoosePlugin(files);
  assert.equal(modType(result), 'bepinex-plugin');
  assert.deepEqual(destinations(result), ['MyMod.dll']);
});

test('loose plugin: mod folder kept, wrapper folder stripped', async () => {
  const files = ['MyMod-1.0\\', 'MyMod-1.0\\MyMod\\', 'MyMod-1.0\\MyMod\\MyMod.dll', 'MyMod-1.0\\MyMod\\README.txt'];
  assert.equal(await claimedBy(files), 'loose');
  assert.deepEqual(destinations(await installers.installLoosePlugin(files)),
    ['MyMod/MyMod.dll', 'MyMod/README.txt']);
});

test('loose plugin: archives with an executable or a doorstop proxy are not claimed', async () => {
  assert.equal(await claimedBy(['Tool\\Tool.exe', 'Tool\\Lib.dll']), undefined);
  assert.equal(await claimedBy(['winhttp.dll', 'Other.dll']), undefined);
});

test('pack lookup: newest MAIN file wins', () => {
  const files = [
    { fileId: 1, name: 'BepInExPack Stormforge 1.0.0', version: '1.0.0', category: 'MAIN', date: 100 },
    { fileId: 5, name: 'BepInExPack Stormforge 1.1.0', version: '1.1.0', category: 'MAIN', date: 200 },
    { fileId: 6, name: 'Optional', version: '1.1.0', category: 'OPTIONAL', date: 300 },
  ];
  assert.deepEqual(newestMainFile(files), { fileId: 5, version: '1.1.0', archiveName: 'BepInExPack Stormforge 1.1.0.zip' });
  assert.equal(newestMainFile([]), undefined);
});

test('pack lookup: falls back to the built-in file on errors', async () => {
  const reasons = [];
  const onFallback = (r) => reasons.push(r);
  assert.deepEqual(await resolvePackFile(onFallback, async () => { throw new Error('offline'); }), FALLBACK_PACK);
  assert.deepEqual(await resolvePackFile(onFallback, async () => ({ errors: ['boom'] })), FALLBACK_PACK);
  assert.deepEqual(await resolvePackFile(onFallback, async () => ({ data: { modFiles: [] } })), FALLBACK_PACK);
  assert.equal(reasons.length, 3);
});
