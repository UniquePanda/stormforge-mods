using System;
using System.Collections.Generic;
using StormforgeMods.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PullBuildMaterials;

/// <summary>
/// The "Pull materials" button below the build menu's Build button. It is a clone of the Build button with all game
/// scripts stripped, so it looks the same but only runs our click handler. The hotkey glyph of the clone is switched
/// from the icon (space bar) to the game's text key label, showing the configured key; label, key and font are
/// refreshed every time a piece is selected, so a language or key change is picked up.
/// Layout: the button is scaled down (ButtonScale) and placed below the Build/Preview buttons; their "ButtonPanel" is
/// raised by the button's height. Pieces with building requirements (crystal pillar, indoors) fill the space above the
/// Build button, so while those are shown the requirements block is pushed up as far as needed (UpdateLayout).
/// </summary>
internal static class PullButton
{
    private const string ButtonName = "PullBuildMaterialsButton";
    private const float ButtonScale = 0.75f; // uniform scale of the clone (a height-only change would be undone by its layout)
    private const float Gap = 6f; // UI units between Build button and our button, and at least above the raised buttons

    private sealed class Entry
    {
        public GameObject Root;
        public TMP_Text Text;
        public TMP_Text KeyText; // null: no key label in the hotkey glyph, the key is put in front of the text instead
        public GameObject KeyRoot;
        public RectTransform RaisedPanel; // button panel raised to make room, null if the parent has a layout group
        public float RaiseOffset;
        public RectTransform RequirementsPanel; // costs + building requirements, pushed up while building requirements show
        public GameObject BuildingRequirements;
        public float PushOffset;
    }

    // Side panel (native pointer) -> our button
    private static readonly Dictionary<IntPtr, Entry> Buttons = new();

    // Panels (native pointer) currently moved up, so a panel is never moved up or back twice
    private static readonly HashSet<IntPtr> RaisedPanels = new();
    private static readonly HashSet<IntPtr> PushedPanels = new();

    /// <summary>
    /// Creates, shows or hides the button of the panel according to General.Enabled. While the mod is disabled no button
    /// is created, an existing one is hidden and the button panel is lowered back to its original position.
    /// </summary>
    internal static void Ensure(BuildSidePanel panel)
    {
        if (panel == null || panel.WasCollected)
            return;

        var buildButton = panel.buildButton;
        if (buildButton == null)
            return;

        bool enabled = Plugin.Enabled.Value;
        if (!Buttons.TryGetValue(panel.Pointer, out var entry) || entry.Root == null)
        {
            if (!enabled)
                return;

            entry = Create(panel, buildButton);
            if (entry == null)
                return;

            Buttons[panel.Pointer] = entry;
        }

        // Shown for Build and Preview alike: pulling is useful before there is enough material for the piece
        if (entry.Root.activeSelf != enabled)
            entry.Root.SetActive(enabled);

        UpdateLayout(entry, enabled);
        if (enabled)
            Refresh(panel, entry);
    }

    /// <summary>
    /// Called every frame while the build menu is open: pushes the requirements block up while building requirements
    /// are shown, and back down when they are not (the game toggles them per selected piece).
    /// </summary>
    internal static void UpdateLayout(BuildSidePanel panel)
    {
        if (panel != null && Buttons.TryGetValue(panel.Pointer, out var entry) && entry.Root != null)
            UpdateLayout(entry, Plugin.Enabled.Value);
    }

    private static void UpdateLayout(Entry entry, bool enabled)
    {
        Move(entry.RaisedPanel, RaisedPanels, enabled, entry.RaiseOffset);

        var requirements = entry.BuildingRequirements;
        bool push = enabled && requirements != null && !requirements.WasCollected && requirements.activeSelf;
        Move(entry.RequirementsPanel, PushedPanels, push, entry.PushOffset);
    }

    /// <summary>Moves rect up by offset (up = true) or back down, at most once in each direction.</summary>
    private static void Move(RectTransform rect, HashSet<IntPtr> movedUp, bool up, float offset)
    {
        if (rect == null || rect.WasCollected || offset <= 0f)
            return;

        if (up ? movedUp.Add(rect.Pointer) : movedUp.Remove(rect.Pointer))
            rect.anchoredPosition += new Vector2(0f, up ? offset : -offset);
    }

    private static void Refresh(BuildSidePanel panel, Entry entry)
    {
        string label = Localization.ButtonLabel;
        string key = KeyName();

        var source = panel.buildButtonText;
        if (entry.Text != null)
        {
            if (source != null && entry.Text.font != source.font)
            {
                entry.Text.font = source.font;
                entry.Text.fontSharedMaterial = source.fontSharedMaterial;
            }

            string text = entry.KeyText == null && key != null ? $"[{key}] {label}" : label;
            if (entry.Text.text != text)
                entry.Text.text = text;
        }

        if (entry.KeyRoot != null && entry.KeyRoot.activeSelf != (key != null))
            entry.KeyRoot.SetActive(key != null);

        if (entry.KeyText != null && key != null && entry.KeyText.text != key)
            entry.KeyText.text = key;
    }

    /// <summary>Display name of the configured key on the current keyboard layout, null if no key is set.</summary>
    private static string KeyName()
    {
        var key = Plugin.PullKey.Value;
        if (key == UnityEngine.InputSystem.Key.None)
            return null;

        try
        {
            var control = UnityEngine.InputSystem.Keyboard.current?[key];
            if (control != null && !string.IsNullOrEmpty(control.displayName))
                return control.displayName.ToUpperInvariant();
        }
        catch (Exception)
        {
            // Fall back to the enum name
        }
        return key.ToString().ToUpperInvariant();
    }

    internal static void Pull(BuildSidePanel panel)
    {
        if (!Plugin.Enabled.Value)
            return;

        var manager = panel._managers?.BuildingModeManager;
        if (manager == null)
        {
            Plugin.Logger.LogWarning("Building mode manager not found");
            return;
        }

        int multiplier = PullRunner.IsShiftHeld() ? Plugin.BulkMultiplier.Value : 1;
        MaterialPuller.Start(manager, panel._selectedBuildingPrefabID, multiplier);
    }

    private static Entry Create(BuildSidePanel panel, Button buildButton)
    {
        var source = buildButton.gameObject;
        string textPath = panel.buildButtonText != null ? UiClone.GetRelativePath(source.transform, panel.buildButtonText.transform) : null;
        string hotkeyPath = panel.buildHotkeyIcon != null ? UiClone.GetRelativePath(source.transform, panel.buildHotkeyIcon.transform) : null;

        // Parts of the game's hotkey glyph: icon (e.g. space bar) or text key label (e.g. "Q")
        var hotkeyIcon = panel.buildHotkeyIcon?.GetComponentInChildren<RobotoGames.Parity.HotkeyIcon>(true);
        string iconRootPath = PathOf(source, hotkeyIcon?._iconRoot);
        string labelRootPath = PathOf(source, hotkeyIcon?._textLabelRoot);
        string labelPath = PathOf(source, hotkeyIcon?._textLabel?.gameObject);

        var clone = UiClone.CloneWithoutGameScripts(source, ButtonName);

        var text = textPath != null
            ? UiClone.Find(clone, textPath)?.GetComponent<TMP_Text>()
            : clone.GetComponentInChildren<TMP_Text>(true);
        if (text == null)
            Plugin.Logger.LogWarning("Text of the Build button not found, pull button has no label");

        var entry = new Entry { Root = clone, Text = text };
        var keyText = labelPath != null && labelRootPath != null ? UiClone.Find(clone, labelPath)?.GetComponent<TMP_Text>() : null;
        if (keyText != null)
        {
            if (iconRootPath != null)
                UiClone.Find(clone, iconRootPath)?.SetActive(false);

            UiClone.Find(clone, labelRootPath)?.SetActive(true);
            entry.KeyText = keyText;
            entry.KeyRoot = hotkeyPath != null ? UiClone.Find(clone, hotkeyPath) : null;
        }
        else
        {
            Plugin.Logger.LogInfo("No key label in the Build button's hotkey glyph, showing the key in the button text");
            if (hotkeyPath != null)
                UiClone.Find(clone, hotkeyPath)?.SetActive(false);
        }

        var button = clone.GetComponent<Button>();
        if (button == null)
        {
            Plugin.Logger.LogWarning("Button component missing in the clone of the Build button, no pull button added");
            UnityEngine.Object.Destroy(clone);
            return null;
        }

        // Instantiate copies the serialized (persistent) listeners of the Build button, so replace the whole event.
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener((UnityAction)(() => OnClick(panel)));
        button.interactable = true;

        Place(source, clone, entry);
        FindRequirements(panel, entry);

        if (Plugin.DiagnosticLogging.Value)
            Plugin.Logger.LogInfo($"Pull button created (hotkey glyph: icon '{iconRootPath}', label '{labelPath}'; "
                + $"raise {entry.RaiseOffset:F1}, requirements '{entry.RequirementsPanel?.name}' / "
                + $"'{entry.BuildingRequirements?.name}', push {entry.PushOffset:F1}). "
                + $"Build button parent:\n{UiClone.DescribeHierarchy(source.transform.parent.parent, 3)}");

        return entry;
    }

    private static string PathOf(GameObject root, GameObject target) =>
        target == null ? null : UiClone.GetRelativePath(root.transform, target.transform);

    private static void OnClick(BuildSidePanel panel)
    {
        try
        {
            if (panel != null && !panel.WasCollected)
                Pull(panel);
        }
        catch (Exception e)
        {
            MaterialPuller.Abort();
            Plugin.Logger.LogError(e);
        }
    }

    /// <summary>
    /// In a layout group the button is simply the next sibling. Otherwise (the case in the build menu: the Build and
    /// Preview buttons overlap in a "ButtonPanel" at the bottom edge of the side panel) it gets the Build button's
    /// anchors and size, is scaled down and goes right below the Build button; UpdateLayout raises the button panel by
    /// the scaled height plus the gap, so both buttons stay inside the side panel.
    /// </summary>
    private static void Place(GameObject source, GameObject clone, Entry entry)
    {
        clone.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
        var parent = source.transform.parent;
        if (parent.GetComponent<LayoutGroup>() != null)
            return;

        var layoutElement = clone.GetComponent<LayoutElement>() ?? clone.AddComponent<LayoutElement>();
        layoutElement.ignoreLayout = true;

        var sourceRect = source.GetComponent<RectTransform>();
        var rect = clone.GetComponent<RectTransform>();
        rect.anchorMin = sourceRect.anchorMin;
        rect.anchorMax = sourceRect.anchorMax;
        rect.pivot = sourceRect.pivot;
        rect.sizeDelta = sourceRect.sizeDelta;
        rect.localScale = new Vector3(ButtonScale, ButtonScale, 1f);

        // Top edge of the clone Gap units below the bottom edge of the Build button (pivot-independent)
        float height = sourceRect.rect.height;
        float below = height * sourceRect.pivot.y + Gap + height * ButtonScale * (1f - rect.pivot.y);
        rect.anchoredPosition = sourceRect.anchoredPosition - new Vector2(0f, below);

        entry.RaisedPanel = parent.TryCast<RectTransform>();
        entry.RaiseOffset = height * ButtonScale + Gap;
    }

    /// <summary>
    /// The block with costs and building requirements (parent of the cost list) and how far it has to move up while
    /// building requirements are shown: the raised button panel must stay Gap units below it. Measured once, before
    /// anything is moved, in the coordinate space of the side panel's detail area.
    /// </summary>
    private static void FindRequirements(BuildSidePanel panel, Entry entry)
    {
        var buttonPanel = entry.RaisedPanel;
        var requirements = panel.requirementItemUIGroup?.transform.parent?.TryCast<RectTransform>();
        if (buttonPanel == null || requirements == null || requirements.parent != buttonPanel.parent)
        {
            Plugin.Logger.LogInfo("Requirements block not found next to the Build button, it is not moved");
            return;
        }

        var space = buttonPanel.parent;
        float gapBefore = Edge(requirements, space, bottom: true) - Edge(buttonPanel, space, bottom: false);
        entry.RequirementsPanel = requirements;
        entry.BuildingRequirements = panel.specialRequirementsContainer;
        entry.PushOffset = Mathf.Max(0f, entry.RaiseOffset + Gap - gapBefore);
    }

    /// <summary>Y of the bottom or top edge of rect in the local space of space.</summary>
    private static float Edge(RectTransform rect, Transform space, bool bottom)
    {
        var corners = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
        rect.GetWorldCorners(corners);
        return space.InverseTransformPoint(corners[bottom ? 0 : 1]).y; // 0 = bottom left, 1 = top left
    }
}
