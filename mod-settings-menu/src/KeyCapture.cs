using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Unity.IL2CPP.Configuration;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ModSettingsMenu;

/// <summary>
/// Waits for a key press for settings of type Key (Input System), KeyCode (legacy input) or KeyboardShortcut (BepInEx).
/// Modifier keys count as a key of their own when they are released without another key.
/// </summary>
internal sealed class KeyCapture
{
    private static readonly Key[] Modifiers =
        { Key.LeftCtrl, Key.RightCtrl, Key.LeftShift, Key.RightShift, Key.LeftAlt, Key.RightAlt, Key.LeftMeta, Key.RightMeta };

    // Keys whose names differ between the two enums. Keyed by value: Key has several names for some values (e.g. AltGr).
    private static readonly Dictionary<Key, KeyCode> SpecialKeyCodes = new()
    {
        [Key.Enter] = KeyCode.Return,
        [Key.LeftCtrl] = KeyCode.LeftControl,
        [Key.RightCtrl] = KeyCode.RightControl,
        [Key.RightAlt] = KeyCode.RightAlt,
        [Key.LeftMeta] = KeyCode.LeftWindows,
        [Key.RightMeta] = KeyCode.RightWindows,
        [Key.ContextMenu] = KeyCode.Menu,
        [Key.Backquote] = KeyCode.BackQuote,
        [Key.PrintScreen] = KeyCode.Print,
        [Key.NumLock] = KeyCode.Numlock,
    };

    private readonly Type _type;
    private readonly Action<object> _done;
    private readonly Action _cancelled;
    private readonly int _startFrame = Time.frameCount;

    private KeyCapture(Type type, Action<object> done, Action cancelled)
    {
        _type = type;
        _done = done;
        _cancelled = cancelled;
    }

    internal static KeyCapture Active { get; private set; }

    internal static bool Supports(Type type) => type == typeof(Key) || type == typeof(KeyCode) || type == typeof(KeyboardShortcut);

    internal static void Start(Type type, Action<object> done, Action cancelled)
    {
        Active?._cancelled();
        Active = new KeyCapture(type, done, cancelled);
    }

    internal static void Cancel()
    {
        var capture = Active;
        Active = null;
        capture?._cancelled();
    }

    /// <summary>Ends the capture without a callback, for when the row no longer exists.</summary>
    internal static void Discard() => Active = null;

    /// <summary>To be called every frame. The frame of the start is skipped: its key press (e.g. Enter) started the capture.</summary>
    internal static void Tick()
    {
        var keyboard = Keyboard.current;
        if (Active == null || keyboard == null || Active._startFrame == Time.frameCount)
            return;

        if (keyboard[Key.Escape].wasPressedThisFrame)
        {
            Cancel();
            return;
        }

        if (keyboard[Key.Delete].wasPressedThisFrame)
        {
            Finish(Key.None, Array.Empty<Key>());
            return;
        }

        var held = Modifiers.Where(m => keyboard[m].isPressed).ToArray();
        foreach (Key key in Enum.GetValues(typeof(Key)))
        {
            if (!IsKeyboardKey(key))
                continue;

            var control = keyboard[key];
            if (Modifiers.Contains(key) ? control.wasReleasedThisFrame : control.wasPressedThisFrame)
            {
                Finish(key, held);
                return;
            }
        }
    }

    private static void Finish(Key key, Key[] modifiers)
    {
        var capture = Active;
        object value;
        if (capture._type == typeof(Key))
        {
            value = key;
        }
        else
        {
            if (!TryGetKeyCode(key, out var keyCode))
                return;

            value = keyCode;
            if (capture._type == typeof(KeyboardShortcut))
            {
                var modifierCodes = modifiers.Select(m => TryGetKeyCode(m, out var code) ? code : KeyCode.None)
                    .Where(code => code != KeyCode.None)
                    .ToArray();
                value = key == Key.None ? KeyboardShortcut.Empty : new KeyboardShortcut(keyCode, modifierCodes);
            }
        }

        Active = null;
        capture._done(value);
    }

    /// <summary>The indexer of Keyboard throws for Key values without a key (None, IMESelected and range markers).</summary>
    private static bool IsKeyboardKey(Key key) => key is >= Key.Space and < Key.IMESelected or >= Key.F13 and <= Key.F24;

    private static bool TryGetKeyCode(Key key, out KeyCode keyCode)
    {
        if (SpecialKeyCodes.TryGetValue(key, out keyCode))
            return true;

        string name = key.ToString();
        if (name.StartsWith("Digit", StringComparison.Ordinal))
            name = "Alpha" + name[5..];
        else if (name.StartsWith("Numpad", StringComparison.Ordinal))
            name = "Keypad" + name[6..];

        return Enum.TryParse(name, out keyCode);
    }
}
