# Mod Settings Menu

AI disclaimer: Claude Code is used in developing this mod. See section **AI Usage** below.

A [BepInEx 6](https://github.com/BepInEx/BepInEx) (IL2CPP) mod for [Stormforge](https://store.steampowered.com/app/2826790/) that lets you change the settings of your installed mods in the game.

- Adds a "Mod Settings" entry below "Settings" in the main menu and in the pause menu.
- Shows the settings of every installed BepInEx mod, one tab per mod, in the look of the game's own settings screen.
- Works with any mod that uses the normal BepInEx configuration. The mods do not have to support it.
- Toggles, sliders, lists, text fields and key bindings, depending on the type of the setting.
- Shows the description and the default value of the selected setting.
- Single settings or all settings of a mod can always be reset to their defaults.
- Changes apply immediately and are saved to the config file of the mod.

The "Mods" entry of the main menu is the game's own mod hub and has nothing to do with this mod.
The game's own settings are not touched.

## Requirements

- Stormforge
- BepInEx Pack for Stormforge ([Nexus Mods](https://www.nexusmods.com/stormforge/mods/1), [GitHub](https://github.com/UniquePanda/stormforge-bepinex-pack))

## Installation

1. Install the BepInEx Pack for Stormforge and start the game once.
2. Download `ModSettingsMenu-<version>.zip` from [Nexus Mods](https://www.nexusmods.com/stormforge/mods/5)
   or the [GitHub releases](https://github.com/UniquePanda/stormforge-mods/releases)
   and extract it into the game folder, next to `Stormforge.exe`.
   The DLL ends up in `BepInEx/plugins/ModSettingsMenu/`.
3. Start the game. `BepInEx/LogOutput.log` should contain `Mod Settings Menu <version> loaded`.

To uninstall, delete the folder `BepInEx/plugins/ModSettingsMenu/`
(and optionally `BepInEx/config/uniquepanda.stormforge.modsettingsmenu.cfg`).

## Usage

Open "Mod Settings" in the main menu or in the pause menu and select a mod at the top (`Q`/`E` or click).

- The circular arrow next to a changed setting resets it. "Reset to Default" resets all settings of the mod.
- Key bindings: click, then press the key. `Escape` cancels, `Delete` removes the key.

## Configuration

`BepInEx/config/uniquepanda.stormforge.modsettingsmenu.cfg` (created on the first start):

| Section | Setting | Default | Description |
|---|---|---|---|
| Debug | `DiagnosticLogging` | `false` | Log details about the menu entries and the settings screen (for development). |

## Known limitations

- Some mods read a setting only once at the start of the game. Such changes take effect after a restart.
- Gamepad support is untested. Single settings can only be reset with the mouse.

## For mod authors

Nothing to do: everything created with `Config.Bind` is shown. `AcceptableValueRange` becomes a slider,
`AcceptableValueList` and enums become a list. Use `SettingChanged` (or read the value every time) to apply changes
immediately. The fields `Browsable`, `ReadOnly`, `DispName`, `Description`, `Category` and `Order` of the common
`ConfigurationManagerAttributes` tag are supported.

## Building

Requirements: .NET SDK 6 or newer, and a Stormforge game folder with the BepInEx pack installed and started once
(the build references `BepInEx/core` and the generated `BepInEx/interop` assemblies).
The mod also compiles the shared helper code in [../shared/](../shared/).

```bash
dotnet build -c Release                                   # builds and copies the DLL to BepInEx/plugins/ModSettingsMenu/
dotnet build -c Release -p:StormforgeDir=/path/to/Stormforge
dotnet build -c Release -p:DeployPlugin=false             # build only
./package.sh                                              # release ZIP in dist/
```

## AI Usage
I (UniquePanda) heavily rely on Claude Code when creating mods in my free time.
I'm a professional software developer in my day job. There I read every line the AI writes.
For fun and free-time projects, I accept AI-written code that "just works" without necessarily reviewing everything to the last detail.
I still look at the code and steer the AI in the desired direction, but I don't apply the same standards I use for my professional work.

The translations of the menu entry and the settings screen were also made with AI and were not checked by native speakers.

## License

MIT, see [LICENSE](../LICENSE).
