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

    private static readonly HashSet<IntPtr> _deathSaid = new();

    public static void OnSceneLoaded() { _lastSaid.Clear(); _deathSaid.Clear(); }

    private static bool _inMyHit;

    private static void Before(Bodypart __instance, WeaponBase weapon, bool noWeaponPlayerAttack)
    {
        _wasSevered = __instance != null && __instance.severed;
        try { _inMyHit = Mine(weapon, noWeaponPlayerAttack); } catch { _inMyHit = false; }
    }

    private static void After(Bodypart __instance, float damage, WeaponBase weapon, bool noWeaponPlayerAttack)
    {
        var mine = _inMyHit;
        _inMyHit = false;
        try
        {
            if (!Settings.HitCalls || __instance == null || !mine) return;
            var enemy = __instance.enemy;
            if (enemy == null) return;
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
            if (killed && _deathSaid.Contains(enemy.Pointer)) return; // a death line already said it
            _lastSaid[enemy.Pointer] = now;
            if (killed && enemy.headExploded) { Died(enemy, Strings.DeathHeadPop, "head exploded"); return; }
            if (killed) _deathSaid.Add(enemy.Pointer);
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

    // ---- Deaths, from the game's own kill paths (decompiled, see FINDINGS "How enemies die") ----

    private static bool _aliveBefore;

    private static void Died(Enemy e, string line, string why)
    {
        if (e == null || !_deathSaid.Add(e.Pointer)) return;
        Log.Info("Hit", $"death: {why}");
        if (Settings.HitCalls) Speech.Say(line, interrupt: false);
    }

    private static bool Alive(Enemy e) => e != null && !e.IsDead();

    /// <summary>
    /// VoxelElement.Sever kills the person when the part's own element (originalVoxelElement) is cut
    /// from a Bodypart with dieOnSever - before Bodypart.Severing marks it severed.
    /// </summary>
    [HarmonyPatch(typeof(VoxelElement), nameof(VoxelElement.Sever))]
    private static class SeverDeath
    {
        private static void Prefix(VoxelElement __instance, out Enemy __state)
        {
            __state = null;
            var bp = __instance?.bodyPart;
            if (bp == null || bp.severed || !__instance.originalVoxelElement || !bp.dieOnSever) return;
            if (Alive(bp.enemy)) __state = bp.enemy;
        }

        private static void Postfix(VoxelElement __instance, Enemy __state)
        {
            try
            {
                if (__state == null || !__state.IsDead() || !(_inMyHit || __state.VeryRecentlyDamagedByThisPlayer())) return;
                var bp = __instance.bodyPart;
                var part = bp != null && bp.isHead ? "head" : HitWords.Part(bp?.gameObject.name ?? "") ?? "body";
                Died(__state, string.Format(Strings.DeathSever, part), "severed " + part);
            }
            catch (Exception ex) { Log.Once("SeverDeath", ex); }
        }
    }

    /// <summary>Enemy.Explode with nothing kept: HeadExploded then Kill (the whole body in chunks).</summary>
    [HarmonyPatch(typeof(Enemy), nameof(Enemy.Explode), typeof(float), typeof(float), typeof(Vector3), typeof(bool), typeof(bool), typeof(float), typeof(float))]
    private static class ExplodeDeath
    {
        private static void Prefix(Enemy __instance) => _aliveBefore = Alive(__instance);
        private static void Postfix(Enemy __instance)
        {
            if (_aliveBefore && __instance != null && __instance.IsDead() && __instance.RecentlyDamagedByPlayer())
                Died(__instance, Strings.DeathExplode, "exploded");
        }
    }

    /// <summary>Fire and poison hurt through Enemy.Damage once a frame in FireUpdate / PoisonUpdate.</summary>
    [HarmonyPatch(typeof(Enemy), nameof(Enemy.FireUpdate))]
    private static class FireDeath
    {
        private static void Prefix(Enemy __instance) => _aliveBefore = __instance != null && __instance.onFire && Alive(__instance);
        private static void Postfix(Enemy __instance)
        {
            if (_aliveBefore && __instance.IsDead() && __instance.RecentlyDamagedByPlayer()) Died(__instance, Strings.DeathFire, "burned");
        }
    }

    [HarmonyPatch(typeof(Enemy), nameof(Enemy.PoisonUpdate))]
    private static class PoisonDeath
    {
        private static void Prefix(Enemy __instance) => _aliveBefore = __instance != null && __instance.poisoned && Alive(__instance);
        private static void Postfix(Enemy __instance)
        {
            if (_aliveBefore && __instance.IsDead() && __instance.RecentlyDamagedByPlayer()) Died(__instance, Strings.DeathPoison, "poisoned");
        }
    }

    [HarmonyPatch(typeof(Bodypart), nameof(Bodypart.Hit))]
    private static class BaseHit
    {
        private static void Prefix(Bodypart __instance, WeaponBase weapon, bool noWeaponPlayerAttack) => Before(__instance, weapon, noWeaponPlayerAttack);
        private static void Postfix(Bodypart __instance, float damage, WeaponBase weapon, bool noWeaponPlayerAttack) =>
            After(__instance, damage, weapon, noWeaponPlayerAttack);
    }

    [HarmonyPatch(typeof(BodyPartArm), nameof(BodyPartArm.Hit))]
    private static class ArmHit
    {
        private static void Prefix(Bodypart __instance, WeaponBase weapon, bool noWeaponPlayerAttack) => Before(__instance, weapon, noWeaponPlayerAttack);
        private static void Postfix(Bodypart __instance, float damage, WeaponBase weapon, bool noWeaponPlayerAttack) =>
            After(__instance, damage, weapon, noWeaponPlayerAttack);
    }

    [HarmonyPatch(typeof(BodyPartHead), nameof(BodyPartHead.Hit))]
    private static class HeadHit
    {
        private static void Prefix(Bodypart __instance, WeaponBase weapon, bool noWeaponPlayerAttack) => Before(__instance, weapon, noWeaponPlayerAttack);
        private static void Postfix(Bodypart __instance, float damage, WeaponBase weapon, bool noWeaponPlayerAttack) =>
            After(__instance, damage, weapon, noWeaponPlayerAttack);
    }
}
