using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// Keyboard attack and block (user's request): G attacks, Y blocks (T until T became the compass), and drop moves from G to X
/// so G does not also drop your weapon. The mouse buttons keep working. Every gameplay
/// action is read through InputSystem.GetButton / GetButtonDown / GetButtonUp /
/// GetButtonTimePressed (action ids in rewired.txt: 2 Attack, 4 Drop, 7 Block), so postfixes
/// there add the keys. Off with Settings.KeyRemap.
/// </summary>
internal static class KeyRemap
{
    private const int Attack = 2, Drop = 4, Throw = 5, Block = 7, Run = 10;
    private static readonly KeyCode[] Keys = { KeyCode.G, KeyCode.Y, KeyCode.X };

    /// <summary>
    /// Which of the mod's keys stands in for this action. The game's "swap attack/throw" and
    /// "swap block/run" options make WeaponAttack read attack from the Throw action and block
    /// from Run (it picks the id from InputSystem.SwapAttackThrow / SwapBlockRun, disassembled),
    /// so G and Y follow the swap and keep meaning attack and block.
    /// </summary>
    private static bool TryKey(int actionID, out KeyCode key)
    {
        var attack = InputSystem.SwapAttackThrow ? Throw : Attack;
        var block = InputSystem.SwapBlockRun ? Run : Block;
        key = actionID == attack ? KeyCode.G : actionID == block ? KeyCode.Y : actionID == Drop ? KeyCode.X : KeyCode.None;
        return key != KeyCode.None;
    }

    private static readonly Dictionary<KeyCode, float> _downAt = new();

    // The game's own gate too: with a popup up, GetButton* return false and must stay false.
    private static bool Active => Settings.KeyRemap && PTTRPlayer.CanControl && !Game.ModMenuBlocking &&
                                  !InputSystem.IsPopupPreventingInput();

    /// <summary>Records when the added keys went down, for GetButtonTimePressed.</summary>
    public static void Tick()
    {
        foreach (var key in Keys)
        {
            if (Input.GetKeyDown(key)) _downAt[key] = Time.time;
            else if (!Input.GetKey(key)) _downAt.Remove(key);
        }
    }

    [HarmonyPatch(typeof(InputSystem), nameof(InputSystem.GetButton))]
    private static class Held
    {
        private static void Postfix(int actionID, ref bool __result)
        {
            if (!Active) return;
            if (actionID == Drop && Input.GetKey(KeyCode.G)) __result = false;
            if (TryKey(actionID, out var key) && Input.GetKey(key)) __result = true;
        }
    }

    [HarmonyPatch(typeof(InputSystem), nameof(InputSystem.GetButtonDown))]
    private static class Down
    {
        private static void Postfix(int actionID, ref bool __result)
        {
            if (!Active) return;
            if (actionID == Drop && Input.GetKeyDown(KeyCode.G)) __result = false;
            if (TryKey(actionID, out var key) && Input.GetKeyDown(key)) __result = true;
        }
    }

    [HarmonyPatch(typeof(InputSystem), nameof(InputSystem.GetButtonUp))]
    private static class Up
    {
        private static void Postfix(int actionID, ref bool __result)
        {
            if (!Active) return;
            if (actionID == Drop && Input.GetKeyUp(KeyCode.G)) __result = false;
            if (TryKey(actionID, out var key) && Input.GetKeyUp(key)) __result = true;
        }
    }

    [HarmonyPatch(typeof(InputSystem), nameof(InputSystem.GetButtonTimePressed))]
    private static class TimePressed
    {
        private static void Postfix(int actionID, ref float __result)
        {
            if (!Active || __result > 0f) return;
            if (TryKey(actionID, out var key) && _downAt.TryGetValue(key, out var at))
                __result = Time.time - at;
        }
    }
}
