using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;

namespace ModSettingsMenu;

/// <summary>
/// Changes settings immediately (including SettingChanged), but writes the .cfg files with a short delay, so that
/// dragging a slider does not write the file for every step.
/// </summary>
internal static class ConfigWriter
{
    private const float SaveDelaySeconds = 0.5f;

    private static readonly HashSet<ConfigFile> Unsaved = new();
    private static float _saveAt;

    internal static void Set(ConfigEntryBase entry, object value, float now)
    {
        var file = entry.ConfigFile;
        bool saveOnSet = file.SaveOnConfigSet;
        file.SaveOnConfigSet = false;

        try
        {
            entry.BoxedValue = value;
        }
        finally
        {
            file.SaveOnConfigSet = saveOnSet;
        }

        Unsaved.Add(file);
        _saveAt = now + SaveDelaySeconds;
    }

    /// <summary>Sets the value from its text form. False if the text is not valid for the setting.</summary>
    internal static bool TrySetText(ConfigEntryBase entry, string text, float now)
    {
        try
        {
            object value = entry.SettingType == typeof(string)
                ? text
                : TomlTypeConverter.ConvertToValue(text.Trim(), entry.SettingType);
            if (value == null || value is float f && !float.IsFinite(f) || value is double d && !double.IsFinite(d))
                return false;

            Set(entry, value, now);
            return true;
        }
        catch (Exception e)
        {
            Plugin.LogDiagnostic($"'{text}' is not valid for {entry.Definition}: {e.Message}");
            return false;
        }
    }

    internal static string ToText(ConfigEntryBase entry, object value) => value switch
    {
        null => string.Empty,
        string s => s,
        IFormattable number when entry.SettingType.IsPrimitive => number.ToString(null, CultureInfo.InvariantCulture),
        _ when TomlTypeConverter.CanConvert(entry.SettingType) => TomlTypeConverter.ConvertToString(value, entry.SettingType),
        _ => value.ToString(),
    };

    internal static void SaveIfDue(float now)
    {
        if (Unsaved.Count > 0 && now >= _saveAt)
            SaveAll();
    }

    internal static void SaveAll()
    {
        foreach (var file in Unsaved)
        {
            try
            {
                file.Save();
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError($"Failed to save {file.ConfigFilePath}: {e.Message}");
            }
        }

        Unsaved.Clear();
    }
}
