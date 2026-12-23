using System;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Lean.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModSettingsMenu;

/// <summary>Adds the "Mod Settings" entry directly below "Settings" in the main menu and in the pause menu.</summary>
internal static class MenuEntries
{
    private const string EntryName = "ModSettingsMenu_MenuEntry";
    private const float PauseMenuMargin = 10f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(LobbyPanel), nameof(LobbyPanel.OnEnable))]
    private static void LobbyPanelOnEnablePostfix(LobbyPanel __instance)
    {
        if (IsExactly<LobbyPanel>(__instance))
            AddBelow(__instance.transform, "ButtonSettings", true);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(LeaveGameDialog), nameof(LeaveGameDialog.OnEnable))]
    private static void LeaveGameDialogOnEnablePostfix(LeaveGameDialog __instance)
    {
        if (!IsExactly<LeaveGameDialog>(__instance))
            return;

        AddBelow(__instance.transform, "SettingsButton", false);
        FitHeight(__instance.transform);
    }

    /// <summary>The pause menu nearly fills the screen height, so it is scaled down if it no longer fits with one more entry.</summary>
    private static void FitHeight(Transform pauseMenu)
    {
        var panel = pauseMenu.Find("PopupContainer")?.TryCast<RectTransform>();
        var screen = pauseMenu.TryCast<RectTransform>();
        if (panel == null || screen == null)
            return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        float available = screen.rect.height - 2f * PauseMenuMargin;
        float scale = available > 0f && panel.rect.height > available ? available / panel.rect.height : 1f;
        panel.localScale = new Vector3(scale, scale, 1f);
        Plugin.LogDiagnostic($"Pause menu height {panel.rect.height:F0} of {screen.rect.height:F0}, scale {scale:F2}");
    }

    private static void AddBelow(Transform menu, string settingsButtonName, bool inMainMenu)
    {
        try
        {
            var original = FindDeep(menu, settingsButtonName);
            if (original == null)
            {
                Plugin.Logger.LogWarning($"Menu button '{settingsButtonName}' not found, no Mod Settings entry added");
                return;
            }

            var existing = original.parent.Find(EntryName);
            if (existing != null)
            {
                SetLabel(existing);
                return;
            }

            // Cloned below an inactive holder, so that nothing of the clone runs before it is reconfigured.
            var holder = new GameObject(EntryName + "Holder");
            holder.SetActive(false);
            try
            {
                var entry = UnityEngine.Object.Instantiate(original.gameObject, holder.transform);
                entry.name = EntryName;

                // The localizers would overwrite the label; the input action components belong to the original button.
                DestroyAll<LeanLocalizedTextMeshProUGUI>(entry);
                DestroyAll<InputLayerActionButton>(entry);
                DestroyAll<InputLayerActionComponent>(entry);

                var button = entry.GetComponent<Button>();
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener((Action)(() => SettingsScreen.Open(inMainMenu)));
                SetLabel(entry.transform);

                entry.transform.SetParent(original.parent, false);
                entry.transform.SetSiblingIndex(original.GetSiblingIndex() + 1);
            }
            finally
            {
                UnityEngine.Object.Destroy(holder);
            }

            Plugin.LogDiagnostic($"Menu entry added below '{settingsButtonName}'");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Failed to add the Mod Settings menu entry: {e}");
        }
    }

    private static void SetLabel(Transform entry)
    {
        foreach (var text in entry.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (text.name == "Text")
                text.text = Localization.Current.Title;
        }
    }

    private static void DestroyAll<T>(GameObject root) where T : Component
    {
        foreach (var component in root.GetComponentsInChildren<T>(true))
            UnityEngine.Object.DestroyImmediate(component);
    }

    internal static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name)
                return t;
        }

        return null;
    }

    /// <summary>
    /// Guard against hooks firing for unrelated objects: IL2CPP folds identical method bodies, so a patched native function
    /// can be shared with other types. Accessing such an object as the wrong type crashes the game.
    /// </summary>
    private static bool IsExactly<T>(Il2CppObjectBase obj) where T : Il2CppObjectBase =>
        obj != null && obj.Pointer != IntPtr.Zero
        && IL2CPP.il2cpp_object_get_class(obj.Pointer) == Il2CppClassPointerStore<T>.NativeClassPtr;
}
