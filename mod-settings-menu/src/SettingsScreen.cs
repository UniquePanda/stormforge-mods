using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ModSettingsMenu;

/// <summary>The mod settings screen: one tab per mod, its settings as rows, details of the selected setting on the right.</summary>
public class SettingsScreen : MonoBehaviour
{
    private const float RepeatDelaySeconds = 0.4f;
    private const float RepeatIntervalSeconds = 0.05f;
    private const float SectionGap = 10f;
    private const float TabBarMargin = 60f;
    private const float ScrollMargin = 20f;
    private const int ListRestoreFrames = 10;

    private readonly List<SettingRow> _rows = new();
    private readonly List<AnimatedToggle> _tabs = new();

    private DialogManager _dialogManager;
    private Closeable _closeable;
    private List<ModInfo> _mods;
    private int _activeMod = -1;
    private Transform _page;
    private Transform _templates;
    private RectTransform _tabBar;
    private TextMeshProUGUI _detailTitle;
    private TextMeshProUGUI _detailText;
    private SettingRow _selectedRow;
    private SettingRow _hoveredRow;
    private SettingRow _listRow;
    private int _listClosedFrame;
    private InputAction _close;
    private InputAction _exit;
    private InputAction _reset;
    private InputAction _nextTab;
    private InputAction _previousTab;
    private bool _wasBlocked = true;
    private RectTransform _viewport;
    private Camera _uiCamera;
    private Vector2 _lastMousePosition;
    private bool _tabBarDirty;
    private bool _tabBarClipped;
    private int _stepDirection;
    private float _nextStepTime;

    public SettingsScreen(IntPtr pointer) : base(pointer)
    {
    }

    internal static void Open(bool inMainMenu)
    {
        try
        {
            var dialogManager = FindFirstObjectByType<DialogManager>();
            var screen = dialogManager.Show(ScreenTemplate.Get(dialogManager), true);
            try
            {
                screen.AddComponent<SettingsScreen>().Init(dialogManager, inMainMenu);
            }
            catch
            {
                screen.GetComponent<Closeable>().Close(true);
                throw;
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Failed to open the mod settings: {e}");
        }
    }

    private void Init(DialogManager dialogManager, bool inMainMenu)
    {
        _dialogManager = dialogManager;
        _closeable = GetComponent<Closeable>();
        _mods = ConfigCatalog.Load();
        _templates = ScreenTemplate.Require(transform, ScreenTemplate.Rows);
        _page = MenuEntries.FindDeep(transform, ScreenTemplate.Page);
        _viewport = _page.GetComponentInParent<ScrollRect>().viewport;
        var canvas = _page.GetComponentInParent<Canvas>().rootCanvas;
        _uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        transform.Find("LobbyBg").gameObject.SetActive(inMainMenu);

        var safeArea = ScreenTemplate.Require(transform, ScreenTemplate.SafeArea);
        ScreenTemplate.Require(safeArea, "ScreenTitle/TitleText").GetComponent<TextMeshProUGUI>().text = Localization.Current.Title;

        var details = MenuEntries.FindDeep(safeArea, "Settings_Nested_DetailedInfo");
        _detailTitle = ScreenTemplate.Require(details, "Title").GetComponent<TextMeshProUGUI>();
        _detailText = ScreenTemplate.Require(details, "Description").GetComponent<TextMeshProUGUI>();
        _detailTitle.richText = _detailText.richText = false;
        _detailTitle.text = _detailText.text = string.Empty;

        InitActions(safeArea);
        AddHint(ScreenTemplate.Require(safeArea, "BottomInteractionBar"));

        _tabBar = ScreenTemplate.Require(safeArea, "TabMenuPanel/TabMenu_Settings").Cast<RectTransform>();
        if (_mods.Count == 0)
        {
            _tabBar.gameObject.SetActive(false);
            _detailTitle.text = Localization.Current.NoMods;
            return;
        }

        for (int i = 0; i < _mods.Count; i++)
            AddTab(i);

        _tabs[0].isOn = true;
        ShowMod(0);
    }

    private void InitActions(Transform safeArea)
    {
        var closeButton = ScreenTemplate.Require(safeArea, "CloseButtonGraphic");
        var bottomBar = ScreenTemplate.Require(safeArea, "BottomInteractionBar");
        var resetButton = ScreenTemplate.Require(bottomBar, "Reset_Button");
        var exitButton = ScreenTemplate.Require(bottomBar, "RightSideButtons/SaveExit_Button");

        _close = ActionOf(closeButton.GetComponent<InputLayerActionComponent>());
        _reset = ActionOf(resetButton.GetComponent<InputLayerActionComponent>());
        _exit = ActionOf(exitButton.GetComponent<InputLayerActionComponent>());
        foreach (var component in GetComponents<InputLayerActionComponent>())
        {
            var action = ActionOf(component);
            if (action.name.Contains("Prev", StringComparison.OrdinalIgnoreCase))
                _previousTab = action;
            else
                _nextTab = action;
        }

        foreach (var action in new[] { _close, _exit, _reset, _nextTab, _previousTab })
        {
            var paths = action?.bindings.ToArray().Select(b => b.effectivePath) ?? Array.Empty<string>();
            Plugin.LogDiagnostic($"Action {action?.name}: {string.Join(", ", paths)}");
        }

        closeButton.GetComponent<Button>().onClick.AddListener((Action)Close);
        exitButton.GetComponent<Button>().onClick.AddListener((Action)Close);
        resetButton.GetComponent<Button>().onClick.AddListener((Action)AskReset);
        resetButton.gameObject.SetActive(_mods.Count > 0);
    }

    private static InputAction ActionOf(InputLayerActionComponent component) =>
        component._inputAction ?? component.inputActionReference.action;

    private void AddHint(Transform bottomBar)
    {
        var hint = Instantiate(_detailText.gameObject, bottomBar).GetComponent<TextMeshProUGUI>();
        hint.name = "Hint";
        hint.text = Localization.Current.RestartHint;
        hint.fontSize = 20f;
        hint.alignment = TextAlignmentOptions.Midline;
        hint.color = new Color(hint.color.r, hint.color.g, hint.color.b, 0.7f);

        var rect = hint.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(1000f, 0f);
    }

    private void AddTab(int index)
    {
        var template = ScreenTemplate.Require(_templates, ScreenTemplate.TabTemplate).gameObject;
        var tab = Instantiate(template, _tabBar).GetComponent<AnimatedToggle>();
        tab.name = $"Tab {_mods[index].Name}";
        foreach (var text in tab.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            text.richText = false;
            text.text = _mods[index].Name;
        }

        tab.group = _tabBar.GetComponent<ToggleGroup>();
        tab.SetIsOnWithoutNotify(false);
        tab.onValueChanged.AddListener((Action<bool>)(isOn =>
        {
            if (isOn)
                ShowMod(index);
        }));
        _tabs.Add(tab);
    }

    private void ShowMod(int index)
    {
        if (index == _activeMod)
            return;

        _activeMod = index;
        KeyCapture.Cancel();
        _rows.Clear();
        _selectedRow = null;
        _hoveredRow = null;
        _listRow = null;
        for (int i = _page.childCount - 1; i >= 0; i--)
        {
            // Destroy only takes effect at the end of the frame, inactive objects are ignored by the layout right away.
            _page.GetChild(i).gameObject.SetActive(false);
            Destroy(_page.GetChild(i).gameObject);
        }

        foreach (var section in _mods[index].Settings.GroupBy(s => s.Section))
        {
            if (_rows.Count > 0)
                AddGap();

            var header = AddRow(ScreenTemplate.HeaderRow).GetComponent<TextMeshProUGUI>();
            header.richText = false;
            header.text = section.Key;
            AddRow(ScreenTemplate.DividerRow);

            foreach (var setting in section)
            {
                try
                {
                    _rows.Add(SettingRow.Create(this, setting));
                }
                catch (Exception e)
                {
                    Plugin.Logger.LogError($"Setting {setting.Entry.Definition} of {_mods[index].Name} cannot be shown: {e}");
                }
            }
        }

        _page.GetComponentInParent<ScrollRect>().verticalNormalizedPosition = 1f;
        if (_rows.Count > 0)
            EventSystem.current?.SetSelectedGameObject(_rows[0].Root);
        RefreshDetails();
        _tabBarDirty = true;
    }

    private void AddGap()
    {
        var gap = new GameObject("Gap");
        gap.AddComponent<RectTransform>().SetParent(_page, false);
        gap.AddComponent<LayoutElement>().preferredHeight = SectionGap;
    }

    internal GameObject AddRow(string template) => Instantiate(ScreenTemplate.Require(_templates, template).gameObject, _page);

    internal GameObject CreateResetButton(Transform row, float size)
    {
        var button = new GameObject("ResetButton");
        button.layer = row.gameObject.layer;
        var rect = button.AddComponent<RectTransform>();
        rect.SetParent(row, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(SettingRow.ControlLeft + SettingRow.ControlWidth + 14f, 0f);
        rect.sizeDelta = new Vector2(size, size);
        button.AddComponent<LayoutElement>().ignoreLayout = true;

        var image = button.AddComponent<Image>();
        image.sprite = ResetIcon.Get();
        image.color = _detailText.color;
        var component = button.AddComponent<Button>();
        component.targetGraphic = image;
        component.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    internal void RefreshDetails()
    {
        if (_mods.Count == 0)
            return;

        _detailTitle.text = _selectedRow?.Setting.Name ?? $"{_mods[_activeMod].Name} {_mods[_activeMod].Version}";
        _detailText.text = _selectedRow?.Details() ?? string.Empty;
    }

    /// <summary>Also runs when a dialog above was closed: its closing key must not close this screen too.</summary>
    private void OnEnable() => _wasBlocked = true;

    private void Update()
    {
        try
        {
            if (_closeable == null)
                return;

            float now = Time.unscaledTime;
            ConfigWriter.SaveIfDue(now);
            UpdateSelection();
            if (_tabBarDirty)
                UpdateTabBar();

            // Keys that end a key capture, a text input, a list or a dialog above must not trigger the screen's actions too.
            // The other handlers may run before or after this one in the same frame, so the state of the last frame counts as well.
            bool blocked = KeyCapture.Active != null || _rows.Any(r => r.IsCapturingInput) || _dialogManager.CurrentDialog != _closeable;
            if (EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = KeyCapture.Active == null;

            KeyCapture.Tick();
            if (!blocked && !_wasBlocked)
            {
                SelectHoveredRow();
                HandleActions(now);
            }

            _wasBlocked = blocked;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Mod settings screen: {e}");
        }
    }

    private void HandleActions(float now)
    {
        if (Performed(_close) || Performed(_exit))
            Close();
        else if (Performed(_reset))
            AskReset();
        else if (Performed(_nextTab))
            SwitchTab(1);
        else if (Performed(_previousTab))
            SwitchTab(-1);
        else
            StepSlider(now);
    }

    private static bool Performed(InputAction action) => action != null && action.WasPerformedThisFrame();

    private void StepSlider(float now)
    {
        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        bool left = keyboard != null && keyboard[Key.LeftArrow].isPressed || gamepad != null && gamepad.dpad.left.isPressed;
        bool right = keyboard != null && keyboard[Key.RightArrow].isPressed || gamepad != null && gamepad.dpad.right.isPressed;
        int direction = (right ? 1 : 0) - (left ? 1 : 0);

        if (direction != _stepDirection)
        {
            _stepDirection = direction;
            _nextStepTime = now + RepeatDelaySeconds;
        }
        else if (now < _nextStepTime)
        {
            return;
        }
        else
        {
            _nextStepTime = now + RepeatIntervalSeconds;
        }

        if (direction != 0)
            _selectedRow?.Step(direction);
    }

    private void SwitchTab(int offset)
    {
        if (_tabs.Count > 1)
            _tabs[(_activeMod + offset + _tabs.Count) % _tabs.Count].isOn = true;
    }

    private void UpdateSelection()
    {
        var selected = EventSystem.current?.currentSelectedGameObject;
        if (RestoreRowAfterList(selected))
            return;

        if (selected == null)
            return;

        var row = _rows.FirstOrDefault(r => selected.transform.IsChildOf(r.Root.transform));
        if (row == null || row == _selectedRow)
            return;

        _selectedRow = row;
        RefreshDetails();
        if (row != _hoveredRow)
            ScrollIntoView(row);
    }

    /// <summary>
    /// The game selects the topmost row shortly after a list was closed; this selects the row of the list again instead.
    /// </summary>
    private bool RestoreRowAfterList(GameObject selected)
    {
        var open = _rows.FirstOrDefault(r => r.IsListOpen);
        if (open != null)
        {
            _listRow = open;
            _listClosedFrame = Time.frameCount;
            return false;
        }

        if (_listRow == null)
            return false;

        if (Time.frameCount > _listClosedFrame + ListRestoreFrames)
        {
            _listRow = null;
            return false;
        }

        if (selected == _listRow.Root)
            return false;

        EventSystem.current?.SetSelectedGameObject(_listRow.Root);
        return true;
    }

    /// <summary>For rows selected with keyboard or gamepad. The first row also shows the header above it.</summary>
    private void ScrollIntoView(SettingRow row)
    {
        var content = _page.GetComponentInParent<ScrollRect>().content;
        if (row == _rows[0])
        {
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, 0f);
            return;
        }

        float top = _viewport.InverseTransformPoint(row.Rect.TransformPoint(row.Rect.rect.max)).y;
        float bottom = _viewport.InverseTransformPoint(row.Rect.TransformPoint(row.Rect.rect.min)).y;
        float above = top + ScrollMargin - _viewport.rect.yMax;
        float below = _viewport.rect.yMin - (bottom - ScrollMargin);
        if (above > 0f)
            content.anchoredPosition -= new Vector2(0f, above);
        else if (below > 0f)
            content.anchoredPosition += new Vector2(0f, below);
    }

    /// <summary>If the tabs are wider than the bar, the bar becomes a clipped area that follows the active tab.</summary>
    private void UpdateTabBar()
    {
        _tabBarDirty = false;
        LayoutRebuilder.ForceRebuildLayoutImmediate(_tabBar);

        var bar = _tabBar.parent.Cast<RectTransform>();
        float available = bar.rect.width - (_tabBarClipped ? 0f : 2f * TabBarMargin);
        float overflow = _tabBar.rect.width - available;
        if (overflow <= 0f)
            return;

        if (!_tabBarClipped)
        {
            _tabBarClipped = true;
            foreach (string icon in new[] { "HotkeyIconLeft", "HotkeyIconRight" })
                ScreenTemplate.Require(_tabBar, icon).SetParent(bar, false);

            var viewport = new GameObject("TabViewport").AddComponent<RectTransform>();
            viewport.SetParent(bar, false);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(TabBarMargin, 0f);
            viewport.offsetMax = new Vector2(-TabBarMargin, 0f);

            // The marker of the active tab hangs out below the bar.
            viewport.gameObject.AddComponent<RectMask2D>().padding = new Vector4(0f, -20f, 0f, -20f);
            _tabBar.SetParent(viewport, false);
        }

        float center = _tabBar.InverseTransformPoint(_tabs[_activeMod].transform.position).x;
        _tabBar.anchoredPosition = new Vector2(Mathf.Clamp(-center, -overflow / 2f, overflow / 2f), _tabBar.anchoredPosition.y);
    }

    /// <summary>
    /// Selects the row below the mouse, so that it is marked and its details are shown. Only when the mouse moves
    /// (keyboard and gamepad keep their selection otherwise) and not while a button is held (dragging a slider).
    /// </summary>
    private void SelectHoveredRow()
    {
        var mouse = Mouse.current;
        if (mouse == null || EventSystem.current == null)
            return;

        var position = mouse.position.ReadValue();
        if (position == _lastMousePosition)
            return;

        _lastMousePosition = position;
        if (mouse.leftButton.isPressed || !RectTransformUtility.RectangleContainsScreenPoint(_viewport, position, _uiCamera))
            return;

        var row = _rows.FirstOrDefault(r => RectTransformUtility.RectangleContainsScreenPoint(r.Rect, position, _uiCamera));
        _hoveredRow = row;
        if (row != null && row != _selectedRow)
            EventSystem.current.SetSelectedGameObject(row.Root);
    }

    private void AskReset()
    {
        if (_mods.Count == 0)
            return;

        var texts = Localization.Current;
        var mod = _mods[_activeMod];
        _dialogManager.ShowTwoButton(texts.ResetQuestion, string.Format(texts.ResetBody, mod.Name),
            texts.Cancel, (Action)(() => { }), texts.Reset, (Action)ResetAll);
    }

    private void ResetAll()
    {
        foreach (var row in _rows.Where(r => !r.Setting.ReadOnly && !r.Setting.IsDefault).ToList())
            row.Reset();
    }

    private void Close() => _closeable.Close(true);

    private void OnDestroy()
    {
        KeyCapture.Discard();
        ConfigWriter.SaveAll();
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = true;
    }
}
