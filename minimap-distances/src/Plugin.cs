using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace MinimapDistances;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("Stormforge.exe")]
public class Plugin : BasePlugin
{
    public const string PluginGuid = "uniquepanda.stormforge.minimapdistances";
    public const string PluginName = "Minimap Distances";
    public const string PluginVersion = "1.0.0";

    internal static ManualLogSource Logger { get; private set; }

    internal static ConfigEntry<bool> Enabled { get; private set; }
    internal static ConfigEntry<bool> OnlyPingsAndWaypoints { get; private set; }
    internal static ConfigEntry<bool> HorizontalOnly { get; private set; }
    internal static ConfigEntry<float> FontSize { get; private set; }
    private static ConfigEntry<bool> _diagnosticLogging;

    private Harmony _harmony;

    public override void Load()
    {
        Logger = Log;

        Enabled = Config.Bind("General", "Enabled", true,
            "Show distance labels on the minimap.");
        OnlyPingsAndWaypoints = Config.Bind("General", "OnlyPingsAndWaypoints", true,
            "Only label the active waypoint and pings. If false, every visible minimap icon gets a label.");
        HorizontalOnly = Config.Bind("General", "HorizontalOnly", true,
            "Ignore height differences (distance on the map plane). Note: Waypoints and pings have no height and are always measured horizontally.");
        FontSize = Config.Bind("Display", "FontSize", 13f,
            "Font size of the distance labels (applies to newly created labels, i.e. after a restart).");
        _diagnosticLogging = Config.Bind("Debug", "DiagnosticLogging", false,
            "Log minimap internals every few seconds (for development).");

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(DistanceLabels));
        if (_diagnosticLogging.Value)
        {
            _harmony.PatchAll(typeof(DiagnosticPatches));
            Logger.LogInfo("Diagnostic logging hooks installed");
        }

        Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
    }
}
