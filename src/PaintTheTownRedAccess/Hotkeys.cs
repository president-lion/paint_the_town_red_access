using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// The mod's own keys, read as raw keyboard state (the game reads input through Rewired;
/// its bindings are in rewired.txt). F12 belongs to NVDA and is never bound. No plain Ctrl:
/// it is the game's crouch key, and NVDA already stops speech on Ctrl.
///   F3   repeat the last line
///   H    health
///   PageUp / PageDown         in a level: previous / next scanned thing; in menus: previous / next tab
///   Ctrl+PageUp / PageDown    scanner category
///   Home                      where the selected thing is
///   Shift+Home                walk there by itself (AutoWalk)
///   End                       beacon on/off
///   Shift+End                 enemy sounds on/off
///   M                         buttons menu (ButtonMenu)
///   L                         player created levels screen: reopen the level list (WorkshopMenu)
///   N / Shift+N               path sounds on/off / say what is open, blocked or a door around you (PathSounds)
///   T / Shift+T               which way you face / turn square to the nearest compass direction (Compass)
///   J                         the open ways around you (Openings)
///   K / Shift+K               turn to the next / previous open way, unexplored first
///   Z                         face the nearest enemy (FaceEnemy)
///   I                         the Beneath: level, gold, energy, shards, exit, pursuer (BeneathWatch)
///   U / Shift+U               weapon, power and stamina / enemies left (FightCues)
///   G / Y / X                 attack / block / drop (KeyRemap patches the game's input)
///   F10  write screen.txt (what is on screen now)
///   F11  write rewired.txt (every input action and its bindings)
/// Left/Right arrows turn in a level: see Turning.
/// </summary>
internal static class Hotkeys
{
    public static void Tick()
    {
        if (Input.GetKeyDown(KeyCode.F3)) Speech.Repeat();

        var ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        var shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (ButtonMenu.Open || WorkshopMenu.Open) return; // the menus read their own keys
        var inPlay = Game.InPlay;

        if (Input.GetKeyDown(KeyCode.PageUp)) Page(-1, ctrl, inPlay);
        if (Input.GetKeyDown(KeyCode.PageDown)) Page(1, ctrl, inPlay);

        if (!inPlay && Input.GetKeyDown(KeyCode.B) && !ctrl && !shift && !TypingInGame()) BrawlersBlunder.Toggle();

        if (inPlay)
        {
            if (Input.GetKeyDown(KeyCode.H)) Game.SayHealth();
            if (Input.GetKeyDown(KeyCode.Z)) FaceEnemy.Turn();
            if (Input.GetKeyDown(KeyCode.V)) WeaponSeek.Toggle();
            if (Input.GetKeyDown(KeyCode.I)) BeneathWatch.Say();
            if (Input.GetKeyDown(KeyCode.U))
            {
                if (shift) FightCues.SayLeft(); else FightCues.Say();
            }
            if (Input.GetKeyDown(KeyCode.J)) Openings.Say();
            if (Input.GetKeyDown(KeyCode.K)) Openings.Face(shift ? -1 : 1);
            if (Input.GetKeyDown(KeyCode.T))
            {
                if (shift) Compass.Square(); else Compass.Say();
            }
            if (Input.GetKeyDown(KeyCode.N))
            {
                if (shift) PathSounds.Describe(); else PathSounds.Toggle();
            }
            if (Input.GetKeyDown(KeyCode.Home))
            {
                if (shift) AutoWalk.Toggle(); else Scanner.SaySelected();
            }
            if (Input.GetKeyDown(KeyCode.End))
            {
                if (shift) EnemyRadar.Toggle(); else Scanner.ToggleBeacon();
            }
        }

        if (Input.GetKeyDown(KeyCode.F11))
        {
            RewiredDump.Write();
            Speech.Say(Strings.InputDumpWritten);
        }

        if (Input.GetKeyDown(KeyCode.F10))
        {
            UiDump.Write();
            Speech.Say(Strings.UiDumpWritten);
        }
    }

    /// <summary>A game text box has focus (level editor names, search fields): letters are text, not keys.</summary>
    private static bool TypingInGame()
    {
        var sel = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
        return sel != null && (sel.GetComponent<UnityEngine.UI.InputField>() != null ||
                               sel.GetComponent<Il2CppTMPro.TMP_InputField>() != null);
    }

    private static void Page(int step, bool ctrl, bool inPlay)
    {
        if (!inPlay) MenuReader.SwitchTab(step);
        else if (ctrl) Scanner.NextCategory(step);
        else Scanner.Cycle(step);
    }
}
