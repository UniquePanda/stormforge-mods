# Pull Build Materials

AI disclaimer: Claude Code is used in developing this mod. See section **AI Usage** below.

A [BepInEx 6](https://github.com/BepInEx/BepInEx) (IL2CPP) mod for [Stormforge](https://store.steampowered.com/app/2826790/) that adds a "Pull materials" button to the build menu.

- Adds a "Pull materials" button below the Build button of the build menu.
- Moves the materials of the selected building piece from the chests around you into your inventory: the same chests
  the game builds from.
- Every click pulls the materials for one more piece. Shift+click pulls the materials for 10 pieces (configurable).
- Shortcut while the build menu is open: `P` (configurable), shown on the button like the game's own hotkeys.
- Shows a short message with the result, including how many items were missing in the chests.
- Translated into all languages of the game.
- Handy for building away from your base: take exactly the materials you need before you leave.

This mod moves items, so it changes game state. It only uses the game's normal item transfer, the same request the
game sends when you move a split stack from a chest into your inventory, so the game checks every transfer as usual.

## Requirements

- Stormforge
- BepInEx Pack for Stormforge ([Nexus Mods](https://www.nexusmods.com/stormforge/mods/1), [GitHub](https://github.com/UniquePanda/stormforge-bepinex-pack))

## Installation

1. Install the BepInEx Pack for Stormforge and start the game once.
2. Download `PullBuildMaterials-<version>.zip` from [Nexus Mods](https://www.nexusmods.com/stormforge/mods/4)
   or the [GitHub releases](https://github.com/UniquePanda/stormforge-mods/releases)
   and extract it into the game folder, next to `Stormforge.exe`.
   The DLL ends up in `BepInEx/plugins/PullBuildMaterials/`.
3. Start the game. `BepInEx/LogOutput.log` should contain `Pull Build Materials <version> loaded`.

To uninstall, delete the folder `BepInEx/plugins/PullBuildMaterials/`
(and optionally `BepInEx/config/uniquepanda.stormforge.pullbuildmaterials.cfg`).

## Usage

1. Open the build menu and select a building piece.
2. Click "Pull materials" (or press `P`). Hold Shift to pull the materials for 10 pieces at once.

Items go into a stack of the same item first, then into a free inventory slot outside the hotbar, then into the hotbar.

## Configuration

`BepInEx/config/uniquepanda.stormforge.pullbuildmaterials.cfg` (created on the first start):

| Section | Setting | Default | Description |
|---|---|---|---|
| General | `Enabled` | `true` | Enable the mod. |
| General | `PullKey` | `P` | Shortcut for the button, only while the build menu is open. Key names of Unity's Input System (e.g. `P`, `O`, `F1`); `None` disables the shortcut. |
| General | `BulkMultiplier` | `10` | Number of building pieces to pull materials for when Shift is held (1 to 100). |
| Display | `ShowToasts` | `true` | Show a short message with the result after pulling. |
| Display | `ButtonLabel` | (empty) | Text of the button. Empty: automatic, in the game's language. |
| Debug | `DiagnosticLogging` | `false` | Log every planned and sent transfer (for development). |

## Known limitations

- There is no gamepad shortcut.
- Co-op is untested.

## Building

Requirements: .NET SDK 6 or newer, and a Stormforge game folder with the BepInEx pack installed and started once
(the build references `BepInEx/core` and the generated `BepInEx/interop` assemblies).
The mod also compiles the shared helper code in [../shared/](../shared/).

```bash
dotnet build -c Release                                   # builds and copies the DLL to BepInEx/plugins/PullBuildMaterials/
dotnet build -c Release -p:StormforgeDir=/path/to/Stormforge
dotnet build -c Release -p:DeployPlugin=false             # build only
./package.sh                                              # release ZIP in dist/
```

## AI Usage
I (UniquePanda) heavily rely on Claude Code when creating mods in my free time.
I'm a professional software developer in my day job. There I read every line the AI writes.
For fun and free-time projects, I accept AI-written code that "just works" without necessarily reviewing everything to the last detail.
I still look at the code and steer the AI in the desired direction, but I don't apply the same standards I use for my professional work.

The translations of the button and the messages were also made with AI and were not checked by native speakers.

## License

MIT, see [LICENSE](../LICENSE).
