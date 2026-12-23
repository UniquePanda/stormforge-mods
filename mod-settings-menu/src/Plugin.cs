using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;

namespace ModSettingsMenu;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("Stormforge.exe")]
public class Plugin : BasePlugin
{
    public const string PluginGuid = "uniquepanda.stormforge.modsettingsmenu";
    public const string PluginName = "Mod Settings Menu";
    public const string PluginVersion = "0.1.0";

    internal static ManualLogSource Logger { get; private set; }

    internal static ConfigEntry<bool> DiagnosticLogging { get; private set; }

    public override void Load()
    {
        Logger = Log;

        DiagnosticLogging = Config.Bind("Debug", "DiagnosticLogging", false,
            "Log details about the menu entries and the settings screen (for development).");

        ClassInjector.RegisterTypeInIl2Cpp<SettingsScreen>();
        new Harmony(PluginGuid).PatchAll(typeof(MenuEntries));

        Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
    }

    internal static void LogDiagnostic(string message)
    {
        if (DiagnosticLogging.Value)
            Logger.LogInfo(message);
    }
}
