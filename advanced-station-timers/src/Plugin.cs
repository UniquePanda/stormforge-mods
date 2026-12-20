using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace AdvancedStationTimers;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("Stormforge.exe")]
public class Plugin : BasePlugin
{
    public const string PluginGuid = "uniquepanda.stormforge.advancedstationtimers";
    public const string PluginName = "Advanced Station Timers";
    public const string PluginVersion = "0.1.0";

    internal static ManualLogSource Logger { get; private set; }

    internal static ConfigEntry<bool> Enabled { get; private set; }
    internal static ConfigEntry<bool> ShowProcessingTotal { get; private set; }
    internal static ConfigEntry<bool> ShowFuelTotal { get; private set; }
    internal static ConfigEntry<bool> WarnLowFuel { get; private set; }
    internal static ConfigEntry<string> LowFuelColor { get; private set; }
    internal static ConfigEntry<bool> DiagnosticLogging { get; private set; }

    private Harmony _harmony;

    public override void Load()
    {
        Logger = Log;

        Enabled = Config.Bind("General", "Enabled", true,
            "Enable the mod.");
        ShowProcessingTotal = Config.Bind("General", "ShowProcessingTotal", true,
            "Show the total time until all queued input items are processed, below the time of the current item.");
        ShowFuelTotal = Config.Bind("General", "ShowFuelTotal", true,
            "Show the total burn time of all loaded fuel, below the time of the fuel currently burning.");
        WarnLowFuel = Config.Bind("General", "WarnLowFuel", true,
            "Color the fuel total when the loaded fuel runs out before all queued items are processed.");

        LowFuelColor = Config.Bind("Display", "LowFuelColor", "#FF8C40",
            "Color of the fuel total when the fuel is not enough (HTML color, e.g. #FF8C40). Only relevant if General.WarnLowFuel is enabled.");

        DiagnosticLogging = Config.Bind("Debug", "DiagnosticLogging", false,
            "Log refining station internals every few seconds while a station dialog is open (for development).");

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(RefineryTotals));

        Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
    }
}
