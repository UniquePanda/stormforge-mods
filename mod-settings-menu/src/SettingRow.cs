using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using RobotoGames.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ModSettingsMenu;

/// <summary>One row of the settings page: label, a control that fits the type of the setting, and a reset button.</summary>
internal sealed class SettingRow
{
    internal const float ControlLeft = 450f;
    internal const float ControlWidth = 455f;

    private const float ResetButtonSize = 30f;
    private const int MaxSliderSteps = 1000;

    private readonly SettingsScreen _screen;
    private readonly Transform _control;
    private Action _refreshControl;
    private GameObject _resetButton;
    private Slider _slider;
    private TMP_InputField _field;
    private TMP_Dropdown _dropdown;

    private SettingRow(SettingsScreen screen, Setting setting, string template)
    {
        _screen = screen;
        Setting = setting;
        Root = screen.AddRow(template);
        Root.name = $"Setting {setting.Entry.Definition}";
        _control = Root.transform.Find(ScreenTemplate.ControlName);

        var label = ScreenTemplate.Require(Root.transform, ScreenTemplate.LabelName).GetComponent<TextMeshProUGUI>();
        label.richText = false;
        label.text = setting.Name;

        // An invisible graphic makes the whole row react to the mouse, not only the control.
        if (Root.GetComponent<Graphic>() == null)
            Root.AddComponent<Image>().color = Color.clear;

        // Only up/down moves between rows, left/right belongs to the slider of the selected row.
        foreach (var selectable in Root.GetComponentsInChildren<Selectable>(true))
        {
            bool isRow = selectable.gameObject == Root;
            selectable.navigation = new Navigation { mode = isRow ? Navigation.Mode.Vertical : Navigation.Mode.None };
        }
    }

    internal Setting Setting { get; }
    internal GameObject Root { get; }
    internal RectTransform Rect => Root.transform.Cast<RectTransform>();

    /// <summary>Message about the last input that replaces the normal details until the row is changed or left.</summary>
    internal string Message { get; set; }

    /// <summary>True while the row handles keys itself, so they must not trigger actions of the screen.</summary>
    internal bool IsCapturingInput => _field != null && _field.isFocused || IsListOpen;

    internal bool IsListOpen => _dropdown != null && _dropdown.IsExpanded;

    private ConfigEntryBase Entry => Setting.Entry;

    internal static SettingRow Create(SettingsScreen screen, Setting setting)
    {
        var type = setting.Entry.SettingType;
        SettingRow row;

        if (setting.ReadOnly || !TomlTypeConverter.CanConvert(type))
        {
            row = new SettingRow(screen, setting, ScreenTemplate.ButtonRow);
            row.InitReadOnly();
        }
        else if (type == typeof(bool))
        {
            row = new SettingRow(screen, setting, ScreenTemplate.ToggleRow);
            row.InitToggle();
        }
        else if (KeyCapture.Supports(type))
        {
            row = new SettingRow(screen, setting, ScreenTemplate.ButtonRow);
            row.InitKey();
        }
        else if (GetChoices(setting.Entry) is { Count: > 0 } choices)
        {
            row = new SettingRow(screen, setting, ScreenTemplate.DropdownRow);
            row.InitDropdown(choices);
        }
        else if (TryGetRange(setting.Entry, out double min, out double max) && (!IsInteger(type) || max - min <= MaxSliderSteps))
        {
            row = new SettingRow(screen, setting, ScreenTemplate.SliderRow);
            row.InitSlider((float)min, (float)max);
        }
        else
        {
            row = new SettingRow(screen, setting, ScreenTemplate.TextRow);
            row.InitText();
        }

        row.AddResetButton();
        row.Refresh();
        return row;
    }

    internal void Refresh()
    {
        _refreshControl();
        if (_resetButton != null)
            _resetButton.SetActive(!Setting.IsDefault);
    }

    internal void Reset() => Apply(Entry.DefaultValue);

    /// <summary>Moves the slider by one step to the left or right, does nothing for other rows.</summary>
    internal void Step(int direction)
    {
        if (_slider != null)
            _slider.value += direction * (_slider.wholeNumbers ? 1f : (_slider.maxValue - _slider.minValue) / 100f);
    }

    internal string Details()
    {
        var texts = Localization.Current;
        var lines = new List<string> { Setting.Description };
        if (_control != null && KeyCapture.Supports(Entry.SettingType) && !Setting.ReadOnly)
            lines.Add(texts.KeyHint);
        if (TryGetRange(Entry, out double min, out double max))
            lines.Add(string.Format(CultureInfo.InvariantCulture, "{0} - {1}", min, max));

        lines.Add(string.Format(texts.DefaultValue, DisplayText(Entry.DefaultValue)));
        if (Message != null)
            lines.Add(Message);

        return string.Join("\n\n", lines.Where(l => !string.IsNullOrWhiteSpace(l)));
    }

    private void Apply(object value)
    {
        Message = null;
        ConfigWriter.Set(Entry, value, Time.unscaledTime);
        Refresh();
        _screen.RefreshDetails();
    }

    private void InitToggle()
    {
        var toggle = Root.GetComponent<Toggle>();
        _refreshControl = () => toggle.SetIsOnWithoutNotify((bool)Entry.BoxedValue);
        toggle.onValueChanged.AddListener((Action<bool>)(value => Apply(value)));
    }

    private void InitSlider(float min, float max)
    {
        var type = Entry.SettingType;
        var valueText = ScreenTemplate.Require(_control, "SliderText").GetComponent<TextMeshProUGUI>();
        valueText.textWrappingMode = TextWrappingModes.NoWrap;

        // Enough decimals for about 100 to 1000 distinct values over the whole range.
        int decimals = IsInteger(type) ? 0 : Math.Clamp(2 - (int)Math.Floor(Math.Log10(Math.Max(max - min, 1e-6f))), 0, 6);

        _slider = _control.GetComponent<Slider>();
        _slider.wholeNumbers = IsInteger(type);
        _slider.minValue = min;
        _slider.maxValue = max;
        _refreshControl = () =>
        {
            _slider.SetValueWithoutNotify(Convert.ToSingle(Entry.BoxedValue, CultureInfo.InvariantCulture));
            valueText.text = DisplayText(Entry.BoxedValue);
        };
        _slider.onValueChanged.AddListener((Action<float>)(value =>
        {
            double rounded = Math.Round((double)value, decimals);
            Apply(Convert.ChangeType(rounded, type, CultureInfo.InvariantCulture));
        }));
    }

    private void InitDropdown(List<object> choices)
    {
        _dropdown = _control.GetComponent<TMP_Dropdown>();
        _dropdown.ClearOptions();

        var options = new Il2CppSystem.Collections.Generic.List<string>();
        foreach (object choice in choices)
            options.Add(DisplayText(choice));
        _dropdown.AddOptions(options);

        _refreshControl = () => _dropdown.SetValueWithoutNotify(choices.IndexOf(Entry.BoxedValue));
        _dropdown.onValueChanged.AddListener((Action<int>)(index => Apply(choices[index])));
        Root.GetComponent<Button>().onClick.AddListener((Action)(() => _dropdown.Show()));
    }

    private void InitText()
    {
        _field = _control.GetComponent<TMP_InputField>();
        _field.contentType = TMP_InputField.ContentType.Standard;
        _field.lineType = TMP_InputField.LineType.SingleLine;
        _field.characterLimit = 0;
        _field.richText = false;

        _refreshControl = () => _field.SetTextWithoutNotify(ConfigWriter.ToText(Entry, Entry.BoxedValue));
        _field.onEndEdit.AddListener((Action<string>)OnTextEntered);
        Root.GetComponent<Button>().onClick.AddListener((Action)StartEditing);
    }

    /// <summary>The game's input field only keeps the focus if the editing starts with a submit (or a click) on the field.</summary>
    private void StartEditing()
    {
        var eventSystem = EventSystem.current;
        eventSystem.SetSelectedGameObject(_field.gameObject);
        _field.Cast<SubmitInputField>().OnSubmit(new BaseEventData(eventSystem));
    }

    private void OnTextEntered(string text)
    {
        if (text == ConfigWriter.ToText(Entry, Entry.BoxedValue))
            return;

        Message = ConfigWriter.TrySetText(Entry, text, Time.unscaledTime) ? null : Localization.Current.InvalidValue;
        Refresh();
        _screen.RefreshDetails();
    }

    private void InitKey()
    {
        var label = ControlLabel();
        _refreshControl = () => label.text = DisplayText(Entry.BoxedValue);
        Root.GetComponentInChildren<Button>(true).onClick.AddListener((Action)(() =>
        {
            KeyCapture.Start(Entry.SettingType, Apply, Refresh);
            label.text = Localization.Current.PressKey;
        }));
    }

    private void InitReadOnly()
    {
        var label = ControlLabel();
        Message = Localization.Current.ReadOnly;
        _refreshControl = () => label.text = ConfigWriter.ToText(Entry, Entry.BoxedValue);
    }

    private TextMeshProUGUI ControlLabel()
    {
        var label = ScreenTemplate.Require(_control, ScreenTemplate.LabelName).GetComponent<TextMeshProUGUI>();
        label.richText = false;
        return label;
    }

    private void AddResetButton()
    {
        if (Setting.ReadOnly || !TomlTypeConverter.CanConvert(Entry.SettingType))
            return;

        _resetButton = _screen.CreateResetButton(Root.transform, ResetButtonSize);
        _resetButton.GetComponent<Button>().onClick.AddListener((Action)Reset);
    }

    private string DisplayText(object value) => value is string { Length: 0 } ? "\"\"" : ConfigWriter.ToText(Entry, value);

    /// <summary>The values to choose from: AcceptableValueList or the names of an enum (not for flags).</summary>
    private static List<object> GetChoices(ConfigEntryBase entry)
    {
        var acceptable = entry.Description.AcceptableValues;
        if (acceptable?.GetType() is { IsGenericType: true } type && type.GetGenericTypeDefinition() == typeof(AcceptableValueList<>))
            return ((Array)type.GetProperty("AcceptableValues").GetValue(acceptable)).Cast<object>().ToList();

        return entry.SettingType.IsEnum && !entry.SettingType.IsDefined(typeof(FlagsAttribute), false)
            ? Enum.GetValues(entry.SettingType).Cast<object>().Distinct().ToList()
            : null;
    }

    private static bool TryGetRange(ConfigEntryBase entry, out double min, out double max)
    {
        min = max = 0;
        var acceptable = entry.Description.AcceptableValues;
        if (!IsNumber(entry.SettingType)
            || acceptable?.GetType() is not { IsGenericType: true } type
            || type.GetGenericTypeDefinition() != typeof(AcceptableValueRange<>))
            return false;

        min = Convert.ToDouble(type.GetProperty("MinValue").GetValue(acceptable), CultureInfo.InvariantCulture);
        max = Convert.ToDouble(type.GetProperty("MaxValue").GetValue(acceptable), CultureInfo.InvariantCulture);
        return max > min;
    }

    private static bool IsNumber(Type type) =>
        IsInteger(type) || type == typeof(float) || type == typeof(double) || type == typeof(decimal);

    private static bool IsInteger(Type type) =>
        type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong)
        || type == typeof(short) || type == typeof(ushort) || type == typeof(byte) || type == typeof(sbyte);
}
