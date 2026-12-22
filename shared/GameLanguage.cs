using System;
using System.Collections.Generic;
using BepInEx.Logging;
using Lean.Localization;

namespace StormforgeMods.Shared;

/// <summary>
/// The game's current language (Lean Localization) and lookup of a mod's own texts for it. Each mod keeps its own text
/// table, keyed by normalized language name (lower case, letters only: "english", "german", "chinesesimplified", ...).
/// Game languages seen on 2026-12-21: English, German, French, Spanish, Italian, Portuguese, Polish, Russian, Ukrainian,
/// Turkish, "Chinese Simplified".
/// </summary>
internal static class GameLanguage
{
    private static string _loggedLanguage;

    /// <summary>Name of the game's current language, null if it cannot be read.</summary>
    internal static string Current(ManualLogSource log = null)
    {
        try
        {
            return LeanLocalization.CurrentLanguage;
        }
        catch (Exception e)
        {
            log?.LogWarning($"Game language not readable: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// The entry of table for the game's current language, fallback if the language is unknown or unreadable.
    /// If logChanges is set, every change of the language is logged once (diagnostics).
    /// </summary>
    internal static T Select<T>(IReadOnlyDictionary<string, T> table, T fallback, ManualLogSource log = null, bool logChanges = false)
    {
        string language = Current(log);
        if (logChanges && language != _loggedLanguage)
        {
            _loggedLanguage = language;
            log?.LogInfo($"Game language: '{language}'");
        }

        return language != null && table.TryGetValue(Normalize(language), out var entry) ? entry : fallback;
    }

    /// <summary>Lower case letters only, e.g. "Chinese Simplified" -> "chinesesimplified".</summary>
    internal static string Normalize(string language)
    {
        var chars = new List<char>(language.Length);
        foreach (char c in language)
        {
            if (char.IsLetter(c))
                chars.Add(char.ToLowerInvariant(c));
        }

        return new string(chars.ToArray());
    }
}
