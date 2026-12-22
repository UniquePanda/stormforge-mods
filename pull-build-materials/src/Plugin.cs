using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine.InputSystem;

namespace PullBuildMaterials;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("Stormforge.exe")]
public class Plugin : BasePlugin
{
    public const string PluginGuid = "uniquepanda.stormforge.pullbuildmaterials";
    public const string PluginName = "Pull Build Materials";
    public const string PluginVersion = "1.0.0";

    internal static ManualLogSource Logger { get; private set; }

    internal static ConfigEntry<bool> Enabled { get; private set; }
    internal static ConfigEntry<Key> PullKey { get; private set; }
    internal static ConfigEntry<int> BulkMultiplier { get; private set; }
    internal static ConfigEntry<bool> ShowToasts { get; private set; }
    internal static ConfigEntry<string> ButtonLabel { get; private set; }
    internal static ConfigEntry<bool> DiagnosticLogging { get; private set; }

    private Harmony _harmony;

    public override void Load()
    {
        Logger = Log;

        Enabled = Config.Bind("General", "Enabled", true,
            "Enable the mod.");
        Enabled.SettingChanged += (_, _) => OnEnabledChanged();
        PullKey = Config.Bind("General", "PullKey", Key.P,
            "Shortcut for the Pull materials button: moves the materials of the selected building piece from nearby storage "
            + "into the inventory (only while the build menu is open). Names as in Unity's Input System, e.g. P, O, F1; "
            + "None disables the shortcut.");
        BulkMultiplier = Config.Bind("General", "BulkMultiplier", 10,
            new ConfigDescription("Number of building pieces to pull materials for when Shift is held while clicking the button or pressing the key.",
                new AcceptableValueRange<int>(1, 100)));
        ShowToasts = Config.Bind("Display", "ShowToasts", true,
            "Show a short message with the result after pulling.");
        ButtonLabel = Config.Bind("Display", "ButtonLabel", "",
            "Text of the pull button. Empty: automatic, in the game's language (English if the language is not supported).");

        DiagnosticLogging = Config.Bind("Debug", "DiagnosticLogging", false,
            "Log every planned and sent transfer (for development).");

        ClassInjector.RegisterTypeInIl2Cpp<PullRunner>();
        AddComponent<PullRunner>();

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(BuildModeHooks));

        Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
    }

    /// <summary>Shows or hides the button of an open build menu right away (e.g. after a change in a config manager).</summary>
    private static void OnEnabledChanged()
    {
        try
        {
            PullButton.Ensure(BuildModeHooks.Panel);
        }
        catch (System.Exception e)
        {
            Logger.LogError(e);
        }
    }
}
