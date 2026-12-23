using System;
using InternalLibraries.UI.Scripts;
using Lean.Localization;
using RobotoGames.Parity;
using RobotoGames.Settings;
using RobotoGames.UI;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace ModSettingsMenu;

/// <summary>
/// Builds the prefab of the mod settings screen from a copy of the game's own settings screen: same look, animations and
/// input layers, but without any script that reads or writes the game's settings. The original stays untouched.
/// </summary>
internal static class ScreenTemplate
{
    internal const string SafeArea = "VerticalContainer/SafeArea";
    internal const string Page = "Page";
    internal const string Rows = "RowTemplates";
    internal const string HeaderRow = "Header";
    internal const string DividerRow = "Divider";
    internal const string ToggleRow = "Toggle";
    internal const string SliderRow = "Slider";
    internal const string DropdownRow = "Dropdown";
    internal const string ButtonRow = "Button";
    internal const string TextRow = "Text";
    internal const string TabTemplate = "Tab";
    internal const string ControlName = "Control";
    internal const string LabelName = "Label";

    private const string SettingsAddress = "UI/Settings";

    private const float FieldInset = 15f;
    private const float FieldFontSize = 22f;

    private static readonly Color FieldColor = new(0.06f, 0.07f, 0.08f, 0.6f);

    private static GameObject _template;

    /// <summary>The prefab for DialogManager.Show; built on first use and kept below an inactive object.</summary>
    internal static GameObject Get(DialogManager dialogManager)
    {
        if (_template != null)
            return _template;

        var holder = new GameObject("ModSettingsMenu_Template");
        holder.SetActive(false);
        UnityEngine.Object.DontDestroyOnLoad(holder);

        try
        {
            var source = Addressables.LoadAssetAsync<GameObject>(SettingsAddress).WaitForCompletion();
            var screen = UnityEngine.Object.Instantiate(source, holder.transform);
            screen.name = "ModSettingsMenu_Screen";
            Build(screen, dialogManager);
            _template = screen;
            return screen;
        }
        catch
        {
            UnityEngine.Object.Destroy(holder);
            throw;
        }
    }

    private static void Build(GameObject screen, DialogManager dialogManager)
    {
        // Localizers of the bottom bar stay (Exit, Reset to Default), all others would overwrite our texts.
        var safeArea = Require(screen.transform, SafeArea);
        foreach (var localizer in screen.GetComponentsInChildren<LeanLocalizedTextMeshProUGUI>(true))
        {
            if (!localizer.transform.IsChildOf(Require(safeArea, "BottomInteractionBar")))
                UnityEngine.Object.DestroyImmediate(localizer);
        }

        DestroyAll<SettingsMenuUI>(screen);
        DestroyAll<SettingsToggle>(screen);
        DestroyAll<SliderExtension>(screen);
        DestroyAll<SettingsSlider>(screen);
        DestroyAll<ResolutionDropdown>(screen);
        DestroyAll<SettingsDropdown>(screen);
        DestroyAll<SettingsKeyBinding>(screen);
        DestroyAll<SettingsDetailsProvider>(screen);
        DestroyAll<CommentComponent>(screen);

        // Jumps to the top when a control inside a row is selected; replaced by SettingsScreen.ScrollIntoView.
        DestroyAll<AutoScroll>(screen);

        // The handlers of the input actions pointed to the removed SettingsMenuUI; SettingsScreen reads the actions itself.
        var video = MenuEntries.FindDeep(screen.transform, "Settings_Nested_Video");
        var page = MenuEntries.FindDeep(screen.transform, "Settings_Nested_Audio");
        var content = page.parent;

        var templates = new GameObject(Rows);
        templates.SetActive(false);
        templates.transform.SetParent(screen.transform, false);
        var display = Require(video, "DisplayContainer");

        Take(Require(video, "Display_HeaderText"), templates, HeaderRow);
        Take(Require(video, "BaseUI_HorizontalDivider"), templates, DividerRow);
        Take(Require(display, "Toggle_VSync"), templates, ToggleRow);
        PrepareRow(Take(Require(display, "SliderGroup_FOV"), templates, SliderRow), "Slider_Fov");
        PrepareRow(Take(Require(display, "Button_SetGamma"), templates, ButtonRow), "HotkeyContainer");

        var dropdown = Take(Require(display, "DropdownGroup_Framerate"), templates, DropdownRow);
        var text = UnityEngine.Object.Instantiate(dropdown.gameObject, templates.transform).transform;
        text.name = TextRow;
        PrepareRow(dropdown, "Dropdown_Framerate");
        PrepareTextRow(text, dialogManager);

        var tabs = Require(safeArea, "TabMenuPanel/TabMenu_Settings");
        Take(Require(tabs, "Video_ToggleButton"), templates, TabTemplate);
        for (int i = tabs.childCount - 1; i >= 0; i--)
        {
            if (tabs.GetChild(i).GetComponent<AnimatedToggle>() != null)
                UnityEngine.Object.DestroyImmediate(tabs.GetChild(i).gameObject);
        }

        page.name = Page;
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            if (content.GetChild(i) != page)
                UnityEngine.Object.DestroyImmediate(content.GetChild(i).gameObject);
        }

        for (int i = page.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(page.GetChild(i).gameObject);

        page.gameObject.SetActive(true);
    }

    private static Transform Take(Transform source, GameObject templates, string name)
    {
        source.SetParent(templates.transform, false);
        source.name = name;
        source.gameObject.SetActive(true);

        foreach (var button in source.GetComponentsInChildren<Button>(true))
            button.onClick = new Button.ButtonClickedEvent();
        foreach (var toggle in source.GetComponentsInChildren<Toggle>(true))
            toggle.onValueChanged = new Toggle.ToggleEvent();
        foreach (var slider in source.GetComponentsInChildren<Slider>(true))
            slider.onValueChanged = new Slider.SliderEvent();
        foreach (var dropdown in source.GetComponentsInChildren<TMP_Dropdown>(true))
            dropdown.onValueChanged = new TMP_Dropdown.DropdownEvent();

        return source;
    }

    /// <summary>
    /// Finds the control by its name in the game's settings, gives it the common name used by SettingRow and makes room
    /// for the reset button on the right.
    /// </summary>
    private static void PrepareRow(Transform row, string gameControlName)
    {
        var control = Require(row, gameControlName).Cast<RectTransform>();
        control.name = ControlName;
        control.sizeDelta = new Vector2(SettingRow.ControlWidth, control.sizeDelta.y);
    }

    private static void PrepareTextRow(Transform row, DialogManager dialogManager)
    {
        UnityEngine.Object.DestroyImmediate(Require(row, "Dropdown_Framerate").gameObject);

        var source = dialogManager._inputFieldDialogContentPrefab.GetComponentInChildren<TMP_InputField>(true);
        var field = UnityEngine.Object.Instantiate(source.gameObject, row).transform.Cast<RectTransform>();
        field.name = ControlName;
        field.anchorMin = field.anchorMax = field.pivot = new Vector2(0f, 1f);
        field.anchoredPosition = new Vector2(SettingRow.ControlLeft, 0f);
        field.sizeDelta = new Vector2(SettingRow.ControlWidth, 40f);

        foreach (var localizer in field.GetComponentsInChildren<LeanLocalizedTextMeshProUGUI>(true))
            UnityEngine.Object.DestroyImmediate(localizer);

        // Light paper look of the dialogs -> dark like the other controls of the settings screen.
        foreach (var image in field.GetComponentsInChildren<Image>(true))
        {
            if (image.name == "Bg")
                image.color = FieldColor;
        }

        var input = field.GetComponent<TMP_InputField>();
        input.textComponent.color = Require(row, LabelName).GetComponent<TextMeshProUGUI>().color;
        input.customCaretColor = true;

        // The original field is higher: its text area would cut off the text here. Same font size and inset as the lists.
        input.textViewport.offsetMin = new Vector2(FieldInset, 0f);
        input.textViewport.offsetMax = new Vector2(-FieldInset, 0f);
        input.textComponent.alignment = TextAlignmentOptions.CaplineLeft;
        input.pointSize = FieldFontSize;
        input.caretColor = input.textComponent.color;

        // Everything else is decoration of the dialog, e.g. the character counter.
        foreach (var text in field.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (text.gameObject != input.textComponent.gameObject)
                text.gameObject.SetActive(false);
        }
    }

    private static void DestroyAll<T>(GameObject root) where T : Component
    {
        foreach (var component in root.GetComponentsInChildren<T>(true))
            UnityEngine.Object.DestroyImmediate(component);
    }

    internal static Transform Require(Transform parent, string path) =>
        parent.Find(path)
        ?? throw new InvalidOperationException($"'{path}' not found below '{parent.name}' (changed by a game update?)");
}
