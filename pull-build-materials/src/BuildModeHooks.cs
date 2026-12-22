using HarmonyLib;

namespace PullBuildMaterials;

/// <summary>
/// Remembers the build menu side panel and adds the pull button to it. InitSideInfo runs whenever a building piece is
/// selected in the menu; it has its own xrefs and 3 callers, so it is not a folded stub.
/// </summary>
[HarmonyPatch]
internal static class BuildModeHooks
{
    internal static BuildSidePanel Panel { get; private set; }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(BuildSidePanel), nameof(BuildSidePanel.InitSideInfo))]
    private static void InitSideInfoPostfix(BuildSidePanel __instance)
    {
        try
        {
            Panel = __instance;
            PullButton.Ensure(__instance);
        }
        catch (System.Exception e)
        {
            Plugin.Logger.LogError(e);
        }
    }

    /// <summary>The side panel if the build menu is open, else null.</summary>
    internal static BuildSidePanel GetOpenPanel()
    {
        var panel = Panel;
        if (panel == null || panel.WasCollected || !panel.IsActive || !panel.gameObject.activeInHierarchy)
            return null;

        return panel;
    }
}
