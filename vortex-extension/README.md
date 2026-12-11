# Vortex Extension for Stormforge

AI disclaimer: Claude Code is used in developing this extension. See section **AI Usage** below.

A [Vortex](https://www.nexusmods.com/about/vortex/) game extension for [Stormforge](https://store.steampowered.com/app/2826790/)
([Nexus Mods](https://www.nexusmods.com/stormforge)).

- Finds the game on Steam.
- Installs the [BepInEx Pack for Stormforge](https://www.nexusmods.com/stormforge/mods/1) automatically.
  - Stock BepInEx, which Vortex would download otherwise, crashes the game.
  - The newest version of the pack is looked up on Nexus Mods when it is downloaded, so a new pack release doesn't need
    an update of this extension.
- Installs BepInEx mods to the right place, whatever the archive layout (see below).

## Requirements

- Stormforge (Steam)
- Vortex

## Installation

Add the game in Vortex.
Vortex downloads and installs the necessary BepInEx Pack when the game is added for the first time.

## Supported archive layouts

| Archive layout | Installer | Deploys to |
|---|---|---|
| BepInEx 6 IL2CPP pack: `winhttp.dll` next to `BepInEx/core/` (the BepInEx Pack for Stormforge) | `stormforge-bepinex-pack` (priority 5) | game folder, as is |
| `BepInEx/...` relative to the game folder (e.g. Minimap Distances) | `stormforge-bepinex-anchored` (22) | `BepInEx/` |
| `plugins/`, `config/` or `patchers/` at the archive root | Vortex's BepInEx extension (10) | `BepInEx/` |
| Bare DLLs, optionally in one mod folder | `stormforge-loose-plugin` (23) | `BepInEx/plugins/` |
| Anything else (e.g. tools with an `.exe`) | Vortex's fallback installer | game folder |

Why the own installers are needed:
- Vortex's BepInEx extension would install the pack with a generated `BepInEx.cfg`. Without the pack's config, BepInEx
  can't find the Unity base libraries for the game's Unity version and fails to start.
- Vortex's BepInEx extension only recognises mod archives that start with `plugins/`, `config/` or `patchers/`.
  Archives that start with `BepInEx/` would end up in `BepInEx/plugins/BepInEx/plugins/...`.

## Development

Requirements: Node.js for the tests (tested with Node.js 26). The extension itself is plain JavaScript without a build step;
`src/` is shipped as is.

```bash
node --test test/   # installer unit tests, fixtures are the file lists of real release archives
./deploy-dev.sh     # runs the tests, copies src/ to %APPDATA%\Vortex\plugins\game-stormforge (from WSL); restart Vortex
./package.sh        # runs the tests, release ZIP in dist/ (files at the archive root)
```

## AI Usage
I (UniquePanda) heavily rely on Claude Code when creating mods in my free time.
I'm a professional software developer in my day job. There I read every line the AI writes.
For fun and free-time projects, I accept AI-written code that "just works" without necessarily reviewing everything to the last detail.
I still look at the code and steer the AI in the desired direction, but I don't apply the same standards I use for my professional work.

## License

MIT, see [LICENSE](../LICENSE).
