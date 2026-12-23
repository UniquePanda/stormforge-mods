using System.Linq;
using UnityEngine;

namespace ModSettingsMenu;

/// <summary>The icon of the reset buttons: the game's rotate icon of the building mode.</summary>
internal static class ResetIcon
{
    private const string SpriteName = "ui_icon_flat_hud_build_Rotate";

    private static Sprite _sprite;

    /// <summary>Null if the sprite is not loaded (the button is a plain square then).</summary>
    internal static Sprite Get()
    {
        if (_sprite == null)
        {
            _sprite = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s => s.name == SpriteName);
            if (_sprite == null)
                Plugin.Logger.LogWarning($"Sprite '{SpriteName}' not found, the reset buttons have no icon");
        }

        return _sprite;
    }
}
