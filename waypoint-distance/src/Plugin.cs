using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace WaypointDistance;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BasePlugin
{
    public const string PluginGuid = "uniquepanda.stormforge.waypointdistance";
    public const string PluginName = "Waypoint Distance";
    public const string PluginVersion = "0.1.0";

    internal static ManualLogSource Logger { get; private set; }

    public override void Load()
    {
        Logger = Log;
        Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
    }
}
