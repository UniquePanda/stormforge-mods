using System;
using BepInEx.Logging;
using RobotoGames.Parity;

namespace StormforgeMods.Shared;

/// <summary>Short on-screen messages through the game's own toast system.</summary>
internal static class Toasts
{
    /// <summary>
    /// Shows text as a UI toast. Failures are logged as warnings, never thrown. The interop wrapper of
    /// ClientToastManager.CreateUIToast dereferences its Nullable parameter, so the optional null default always throws:
    /// an empty Nullable is passed instead.
    /// </summary>
    internal static void Show(ClientToastManager toastManager, string text, ManualLogSource log)
    {
        if (toastManager == null || toastManager.WasCollected || string.IsNullOrEmpty(text))
            return;

        try
        {
            toastManager.CreateUIToast(text, null, new Il2CppSystem.Nullable<float>());
        }
        catch (Exception e)
        {
            log?.LogWarning($"Toast failed: {e.Message}");
        }
    }
}
