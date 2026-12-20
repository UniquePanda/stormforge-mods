using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdvancedStationTimers;

/// <summary>
/// The extra rows below the game's remaining time displays, showing the total in brackets. Each row is a clone of the
/// game's time container (clock icon + time text, in a horizontal layout group), so font and alignment match, placed
/// one row height below the original. The icon is disabled but keeps its space, so the times stay aligned. Game
/// scripts are stripped from the clone, so only the Unity UI components remain.
/// </summary>
internal static class TotalRows
{
    private const string RowName = "AdvancedStationTimersTotal";

    // Offset below the original, in heights of the original row: the taller of container and time text. The text can
    // be taller than its container (observed for the processing time: 32 vs. 24 units; the fuel time: 24 vs. 24).
    private const float RowSpacing = 1.02f;
    private const float FontScale = 0.8f; // total font size relative to the text of the game's time

    private sealed class Row
    {
        public GameObject Root;
        public TMP_Text Text;
    }

    // Game time container (native pointer) -> our row below it.
    private static readonly Dictionary<IntPtr, Row> Rows = new();
    private static readonly List<IntPtr> StaleRows = new();

    /// <summary>Shows the total below the game's time container; totalMS &lt;= 0 hides it.</summary>
    internal static void Set(GameObject container, TMP_Text gameText, long totalMS, string color)
    {
        if (container == null || gameText == null)
            return;

        var show = totalMS > 0 && container.activeInHierarchy && !string.IsNullOrEmpty(gameText.text);
        if (!Rows.TryGetValue(container.Pointer, out var row) || row.Root == null)
        {
            if (!show)
                return;

            row = Create(container, gameText);
            if (row == null)
                return;

            Rows[container.Pointer] = row;
            Prune();
        }
        if (row.Root.activeSelf != show)
            row.Root.SetActive(show);

        if (!show)
            return;

        var text = Format(totalMS, color);
        if (!string.Equals(row.Text.text, text, StringComparison.Ordinal))
            row.Text.text = text;
    }

    private static string Format(long totalMS, string color)
    {
        // Whole seconds only: the game's formatter rounds the seconds part up on its own, so e.g. 179.6 s became
        // "02:60". Rounding up to whole seconds first gives "03:00" and ticks in step with the game's own display.
        var seconds = (float)Math.Ceiling(totalMS / 1000.0);
        var time = $"({RefiningMachineUIDialogController.GetTimeRemainingDisplayString(seconds)})";

        return string.IsNullOrEmpty(color) ? time : $"<color={color}>{time}</color>";
    }

    private static Row Create(GameObject container, TMP_Text gameText)
    {
        var textPath = GetRelativePath(container.transform, gameText.transform);
        if (textPath == null)
        {
            Plugin.Logger.LogWarning($"Time text '{gameText.name}' is not inside container '{container.name}', no total shown");
            return null;
        }

        var clone = CloneWithoutGameScripts(container);
        var cloneText = (textPath.Length == 0 ? clone.transform : clone.transform.Find(textPath))?.GetComponent<TMP_Text>();
        if (cloneText == null)
        {
            Plugin.Logger.LogWarning($"Time text not found in the clone of '{container.name}', no total shown");
            UnityEngine.Object.Destroy(clone);
            return null;
        }

        cloneText.richText = true;
        cloneText.enableAutoSizing = false;
        cloneText.fontSize = gameText.fontSize * FontScale;

        // Disabled, not deactivated: the layout group keeps the icon's space, so the times stay aligned.
        var icon = FindIcon(clone, cloneText);
        if (icon != null)
            icon.enabled = false;

        // Not part of any layout group of the parent; placed one row below the original instead.
        var layoutElement = clone.GetComponent<LayoutElement>() ?? clone.AddComponent<LayoutElement>();
        layoutElement.ignoreLayout = true;

        var sourceRect = container.GetComponent<RectTransform>();
        var rect = clone.GetComponent<RectTransform>();
        rect.anchorMin = sourceRect.anchorMin;
        rect.anchorMax = sourceRect.anchorMax;
        rect.pivot = sourceRect.pivot;
        rect.sizeDelta = sourceRect.sizeDelta;

        var rowHeight = Mathf.Max(sourceRect.rect.height, gameText.rectTransform.rect.height);
        rect.anchoredPosition = sourceRect.anchoredPosition - new Vector2(0f, rowHeight * RowSpacing);
        clone.transform.SetSiblingIndex(container.transform.GetSiblingIndex() + 1);

        var row = new Row { Root = clone, Text = cloneText };
        if (Plugin.DiagnosticLogging.Value)
            Plugin.Logger.LogInfo($"[Diag] Total row created for '{container.name}':\n{DescribeHierarchy(container.transform, 1)}");

        return row;
    }

    /// <summary>
    /// Instantiates the container below an inactive holder, so no script of the clone runs (no Awake/OnEnable),
    /// removes everything that is not a Unity or TextMeshPro component, then moves it next to the original.
    /// </summary>
    private static GameObject CloneWithoutGameScripts(GameObject source)
    {
        var holder = new GameObject(RowName + "Holder");
        holder.SetActive(false);

        try
        {
            var clone = UnityEngine.Object.Instantiate(source, holder.transform);
            clone.name = RowName;

            foreach (var component in clone.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                    continue;

                var ns = component.GetIl2CppType().Namespace ?? string.Empty;
                if (!ns.StartsWith("UnityEngine", StringComparison.Ordinal) && !ns.StartsWith("TMPro", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(component);
            }

            clone.transform.SetParent(source.transform.parent, false);
            return clone;
        }
        finally
        {
            UnityEngine.Object.Destroy(holder);
        }
    }

    /// <summary>The clock icon: the first image of the row that is not part of the time text.</summary>
    private static Graphic FindIcon(GameObject root, TMP_Text text)
    {
        foreach (var image in root.GetComponentsInChildren<Image>(true))
        {
            if (image != null && !image.transform.IsChildOf(text.transform))
                return image;
        }

        return null;
    }

    private static string GetRelativePath(Transform root, Transform target)
    {
        var parts = new List<string>();
        for (var t = target; t != null; t = t.parent)
        {
            if (t == root)
            {
                parts.Reverse();
                return string.Join("/", parts);
            }

            parts.Add(t.name);
        }

        return null;
    }

    private static void Prune()
    {
        StaleRows.Clear();
        foreach (var entry in Rows)
        {
            if (entry.Value.Root == null)
                StaleRows.Add(entry.Key);
        }

        foreach (var key in StaleRows)
            Rows.Remove(key);
    }

    private static string DescribeHierarchy(Transform t, int depth)
    {
        var sb = new StringBuilder();
        var rect = t.TryCast<RectTransform>();
        sb.Append(new string(' ', depth * 2)).Append(t.name).Append(t.gameObject.activeSelf ? "" : " (inactive)");
        if (rect != null)
            sb.Append($" rect={rect.rect.width:F0}x{rect.rect.height:F0} pos={rect.anchoredPosition} pivot={rect.pivot}");

        sb.Append(" [");
        foreach (var component in t.GetComponents<Component>())
        {
            if (component != null)
                sb.Append(component.GetIl2CppType().Name).Append(' ');
        }

        sb.Append(']');

        for (var i = 0; i < t.childCount; i++)
            sb.Append('\n').Append(DescribeHierarchy(t.GetChild(i), depth + 1));

        return sb.ToString();
    }
}
