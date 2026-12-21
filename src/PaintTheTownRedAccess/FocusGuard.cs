using Il2CppRewired;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// Keeps what you type in other programs out of the game. The game is built to run in the
/// background, and Rewired goes on reading the keyboard and mouse there (its own
/// ignoreInputWhenAppNotInFocus is read-only at run time). So both are switched off in Rewired
/// while another window is in front, and back on when the game's window returns.
/// The game keeps running, so co-op is not dropped.
/// </summary>
internal static class FocusGuard
{
    private static bool _keyboardOff, _mouseOff;

    public static void Tick()
    {
        var focused = Application.isFocused;
        if (focused && !_keyboardOff && !_mouseOff) return;
        if (!ReInput.isReady) return;
        Switch(ReInput.controllers.Keyboard, focused, ref _keyboardOff);
        Switch(ReInput.controllers.Mouse, focused, ref _mouseOff);
    }

    private static void Switch(Controller c, bool focused, ref bool off)
    {
        if (c == null) return;
        if (!focused && c.enabled)
        {
            c.enabled = false;
            off = true;
            Log.Info("Focus", $"{c.name} off, another window is in front");
        }
        else if (focused && off)
        {
            c.enabled = true;
            off = false;
            Log.Info("Focus", $"{c.name} back on");
        }
    }
}
