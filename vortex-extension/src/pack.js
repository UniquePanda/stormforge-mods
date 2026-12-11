// Looks up the newest MAIN file of the BepInEx Pack for Stormforge on Nexus Mods, so a new pack release is used
// without an extension update.
const https = require('https');

const { BEPINEX_PACK, NEXUS_GAME_ID } = require('./common');

const GRAPHQL_URL = 'https://api.nexusmods.com/v2/graphql';
const TIMEOUT_MS = 10000;
const QUERY = 'query($modId: ID!, $gameId: ID!) { modFiles(modId: $modId, gameId: $gameId) '
  + '{ fileId name version category date } }';

/** The newest file known when this extension was released. Used when Nexus Mods can't be asked. */
const FALLBACK_PACK = {
  fileId: BEPINEX_PACK.fallbackFileId,
  version: BEPINEX_PACK.fallbackVersion,
  archiveName: BEPINEX_PACK.fallbackArchiveName,
};

/** Newest MAIN file of a modFiles list as { fileId, version, archiveName }, or undefined if there is none. */
function newestMainFile(files) {
  const main = files
    .filter((f) => f.category === 'MAIN' && Number.isInteger(f.fileId))
    .sort((a, b) => b.date - a.date || b.fileId - a.fileId);
  if (main.length === 0) {
    return undefined;
  }
  const { fileId, name, version } = main[0];
  return { fileId, version, archiveName: `${name}.zip` };
}

/**
 * Current pack file from the public Nexus Mods API. Never rejects: on any failure it returns FALLBACK_PACK and
 * reports the reason through onFallback. post is injectable for tests.
 */
async function resolvePackFile(onFallback = () => undefined, post = postJson) {
  try {
    const res = await post(GRAPHQL_URL, {
      query: QUERY,
      variables: { modId: String(BEPINEX_PACK.modId), gameId: String(NEXUS_GAME_ID) },
    });
    const files = res?.data?.modFiles;
    if (!Array.isArray(files)) {
      onFallback(`unexpected API response: ${JSON.stringify(res?.errors ?? res).slice(0, 300)}`);
      return FALLBACK_PACK;
    }
    const newest = newestMainFile(files);
    if (newest === undefined) {
      onFallback('the pack page has no MAIN file');
      return FALLBACK_PACK;
    }
    return newest;
  } catch (err) {
    onFallback(err instanceof Error ? err.message : String(err));
    return FALLBACK_PACK;
  }
}

function postJson(url, body) {
  return new Promise((resolve, reject) => {
    const payload = JSON.stringify(body);
    const req = https.request(url, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'Content-Length': Buffer.byteLength(payload),
        'User-Agent': 'Vortex game-stormforge',
      },
      timeout: TIMEOUT_MS,
    }, (res) => {
      const chunks = [];
      res.on('data', (c) => chunks.push(c));
      res.on('end', () => {
        if ((res.statusCode ?? 0) >= 400) {
          reject(new Error(`HTTP ${res.statusCode}`));
          return;
        }
        try {
          resolve(JSON.parse(Buffer.concat(chunks).toString('utf8')));
        } catch {
          reject(new Error('response is not JSON'));
        }
      });
    });
    req.on('timeout', () => req.destroy(new Error('request timed out')));
    req.on('error', reject);
    req.end(payload);
  });
}

module.exports = { FALLBACK_PACK, newestMainFile, resolvePackFile };
