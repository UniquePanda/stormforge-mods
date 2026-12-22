using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PullBuildMaterials;

/// <summary>Polls the hotkey every frame (only while the build menu is open) and drives the running pull job.</summary>
public class PullRunner : MonoBehaviour
{
    public PullRunner(IntPtr ptr) : base(ptr)
    {
    }

    private void Update()
    {
        try
        {
            // Disabled while a pull runs: drop it instead of freezing it (sent transfers are already done on the server)
            if (!Plugin.Enabled.Value)
            {
                MaterialPuller.Abort();
                return;
            }

            MaterialPuller.Tick();

            var openPanel = BuildModeHooks.GetOpenPanel();
            if (openPanel != null)
                PullButton.UpdateLayout(openPanel);

            // Key.None disables the shortcut (the keyboard indexer throws for it)
            var key = Plugin.PullKey.Value;
            var keyboard = Keyboard.current;
            if (key == Key.None || keyboard == null || !keyboard[key].wasPressedThisFrame)
                return;

            if (openPanel != null)
                PullButton.Pull(openPanel);
        }
        catch (Exception e)
        {
            MaterialPuller.Abort();
            Plugin.Logger.LogError(e);
        }
    }

    internal static bool IsShiftHeld()
    {
        var keyboard = Keyboard.current;
        return keyboard != null && (keyboard[Key.LeftShift].isPressed || keyboard[Key.RightShift].isPressed);
    }
}
