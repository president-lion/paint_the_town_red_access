using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// Says where your hits land: "smashed their head", "nice! sliced off their left arm". Every hit on a
/// person goes through Bodypart.Hit (overridden by BodyPartArm and BodyPartHead) on the collider part
/// that was struck; the part's object name gives the body part (HitWords), the weapon's sound type the
/// verb. Only your own hits: your fists (noWeaponPlayerAttack, or arms under the player) and weapons
/// you last held, thrown ones included. One line per person per blow. Setting: HitCalls.
/// </summary>
internal static class HitCalls
{
    private static readonly Dictionary<IntPtr, float> _lastSaid = new();
    private static readonly HashSet<string> _logged = new();
    private static bool _wasSevered;

    public static void OnSceneLoaded() => _lastSaid.Clear();

    private static void Before(Bodypart __instance) => _wasSevered = __instance != null && __instance.severed;

    private static void After(Bodypart __instance, float damage, WeaponBase weapon, bool noWeaponPlayerAttack)
    {
        try
        {
            if (!Settings.HitCalls || __instance == null) return;
            var enemy = __instance.enemy;
            if (enemy == null || !Mine(weapon, noWeaponPlayerAttack)) return;
            var now = Time.unscaledTime;
            if (_lastSaid.TryGetValue(enemy.Pointer, out var t) && now - t < 0.25f) return;

            var raw = __instance.gameObject.name;
            var part = __instance.isHead ? "head" : HitWords.Part(raw) ?? "body";
            if (_logged.Count < 60 && _logged.Add(raw)) Log.Info("Hit", $"part object \"{raw}\" = {part}");

            var type = 18; // Punch
            if (weapon != null)
            {
                type = (int)weapon.soundWeaponType;
                var arms = weapon.TryCast<ArmsWeapon>();
                if (arms != null) type = arms.isKick ? 19 : 18;
            }
            var severed = !_wasSevered && __instance.severed;
            var killed = enemy.IsDead();
            _lastSaid[enemy.Pointer] = now;
            Speech.Say(HitWords.Line(type, damage, part, severed, killed), interrupt: false);
        }
        catch (Exception ex) { Log.Once("HitCalls", ex); }
    }

    private static bool Mine(WeaponBase weapon, bool noWeaponPlayerAttack)
    {
        if (weapon == null) return noWeaponPlayerAttack;
        if (weapon.wasLastHeldByThisPlayer) return true;
        return weapon.GetComponentInParent<PTTRPlayer>() != null || weapon.GetComponentInParent<PTTRCamera>() != null;
    }

    [HarmonyPatch(typeof(Bodypart), nameof(Bodypart.Hit))]
    private static class BaseHit
    {
        private static void Prefix(Bodypart __instance) => Before(__instance);
        private static void Postfix(Bodypart __instance, float damage, WeaponBase weapon, bool noWeaponPlayerAttack) =>
            After(__instance, damage, weapon, noWeaponPlayerAttack);
    }

    [HarmonyPatch(typeof(BodyPartArm), nameof(BodyPartArm.Hit))]
    private static class ArmHit
    {
        private static void Prefix(Bodypart __instance) => Before(__instance);
        private static void Postfix(Bodypart __instance, float damage, WeaponBase weapon, bool noWeaponPlayerAttack) =>
            After(__instance, damage, weapon, noWeaponPlayerAttack);
    }

    [HarmonyPatch(typeof(BodyPartHead), nameof(BodyPartHead.Hit))]
    private static class HeadHit
    {
        private static void Prefix(Bodypart __instance) => Before(__instance);
        private static void Postfix(Bodypart __instance, float damage, WeaponBase weapon, bool noWeaponPlayerAttack) =>
            After(__instance, damage, weapon, noWeaponPlayerAttack);
    }
}
