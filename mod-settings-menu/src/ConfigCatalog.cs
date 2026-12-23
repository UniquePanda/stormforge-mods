using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;

namespace ModSettingsMenu;

/// <summary>One setting of a mod with the information needed to show it.</summary>
internal sealed class Setting
{
    internal ConfigEntryBase Entry { get; init; }
    internal string Section { get; init; }
    internal string Name { get; init; }
    internal string Description { get; init; }
    internal bool ReadOnly { get; init; }
    internal int Order { get; init; }

    internal bool IsDefault => Equals(Entry.BoxedValue, Entry.DefaultValue);
}

/// <summary>A loaded mod that has at least one visible setting.</summary>
internal sealed record ModInfo(string Name, string Version, List<Setting> Settings);

/// <summary>Reads the settings of all loaded BepInEx plugins from their ConfigFile, no integration by the mods needed.</summary>
internal static class ConfigCatalog
{
    internal static List<ModInfo> Load()
    {
        var mods = new List<ModInfo>();
        foreach (var plugin in IL2CPPChainloader.Instance.Plugins.Values)
        {
            try
            {
                if (plugin.Instance is not BasePlugin { Config: { } config })
                    continue;

                var settings = config.Keys.Select(definition => Create(config[definition])).Where(s => s != null).ToList();
                if (settings.Count > 0)
                    mods.Add(new ModInfo(plugin.Metadata.Name, plugin.Metadata.Version.ToString(), Sort(settings)));
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning($"Settings of {plugin.Metadata?.Name} not readable: {e}");
            }
        }

        return mods.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Keeps the order of the mod for sections and settings, debug sections last, explicit Order values first.</summary>
    private static List<Setting> Sort(List<Setting> settings) =>
        settings.GroupBy(s => s.Section)
            .OrderBy(g => g.Key.StartsWith("Debug", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            .SelectMany(g => g.OrderByDescending(s => s.Order))
            .ToList();

    private static Setting Create(ConfigEntryBase entry)
    {
        // Common convention of BepInEx config managers: an object of a class with this name in the description's tags.
        var attributes = entry.Description.Tags?.FirstOrDefault(t => t?.GetType().Name == "ConfigurationManagerAttributes");
        if (Read<bool?>(attributes, "Browsable") == false)
            return null;

        return new Setting
        {
            Entry = entry,
            Section = Read<string>(attributes, "Category") ?? SplitWords(entry.Definition.Section),
            Name = Read<string>(attributes, "DispName") ?? SplitWords(entry.Definition.Key),
            Description = Read<string>(attributes, "Description") ?? entry.Description.Description ?? string.Empty,
            ReadOnly = Read<bool?>(attributes, "ReadOnly") == true,
            Order = Read<int?>(attributes, "Order") ?? 0,
        };
    }

    private static T Read<T>(object attributes, string field) =>
        attributes?.GetType().GetField(field, BindingFlags.Public | BindingFlags.Instance)?.GetValue(attributes) is T value
            ? value
            : default;

    /// <summary>"BulkMultiplier" -> "Bulk Multiplier"; names that already contain spaces stay as they are.</summary>
    private static string SplitWords(string name) =>
        name.Contains(' ') ? name : Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ").Replace('_', ' ');
}
