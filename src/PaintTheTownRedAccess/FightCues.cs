using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// The course of a fight as sounds: enemies killed, knocked down and back up, one close behind you,
/// your own hurts and blocks, a loop while you are nearly dead, an empty gun, and running out of
/// breath. U says weapon, power and stamina; Shift+U how many enemies are left.
/// The game has its own sounds for a power that is ready (PowerHUD) and a kick that is (KickHUD).
/// Everything is polled except blocks, which come from CombatLog's patch. Off with Settings.FightSounds.
/// </summary>
internal static class FightCues
{
    private const float LowHealth = 0.3f;
    private const float KillRange = 40f, FallRange = 15f;

    private sealed class Track
    {
        public Enemy Enemy;
        public Vector3 At;
        public bool Down, Behind;
    }

    private static readonly Dictionary<IntPtr, Track> _tracks = new();
    private static readonly List<IntPtr> _gone = new();
    private static float _nextTick, _lastBehind, _nextFall, _hurtAt, _health = -1f, _stamina;
    private static IntPtr _low, _hurt, _blocked, _gun;
    private static int _shots;

    public static void OnSceneLoaded()
    {
        _tracks.Clear();
        _health = -1f;
        _stamina = 0f;
        _gun = IntPtr.Zero;
        _shots = 0;
        Silence();
    }

    private static void Silence()
    {
        Fmod.Stop(_low);
        _low = IntPtr.Zero;
    }

    public static void Tick()
    {
        if (!Settings.FightSounds || !Game.InPlay) { Silence(); return; }
        var p = Game.Player;
        if (p == null) return;
        Health(p);

        var now = Time.unscaledTime;
        if (now < _nextTick) return;
        _nextTick = now + 0.05f;
        Enemies(now);
        Held(p);

        var stamina = p.kickCooldown;
        if (FightLogic.WornOut(_stamina, stamina)) Cues.Play2D(Cues.Cue.Tired, 0.6f);
        _stamina = stamina;
    }

    private static void Health(PTTRPlayer p)
    {
        var h = p.health;
        var lost = _health - h;
        _health = h;
        if (lost > 0.004f)
        {
            // Beams and fire take a little many times a second: one sound now and then is enough.
            var now = Time.unscaledTime;
            if (now >= _hurtAt)
            {
                _hurtAt = now + (lost < 0.05f ? 0.7f : 0.15f);
                Fmod.Stop(_hurt);
                _hurt = Cues.Play2D(Cues.Cue.Hurt, 0.3f + 0.4f * Mathf.Clamp01(lost / 0.3f));
            }
        }
        if (h > 0f && h <= LowHealth)
            _low = Cues.Loop(Cues.Cue.LowHealth, _low, new Placement(0f, FightLogic.LowHealthVolume(h, LowHealth), 1f));
        else Silence();
    }

    /// <summary>From CombatLog's GetPunched patch.</summary>
    public static void Blow(bool landed, bool blocking, float damage, float before, float after)
    {
        Duel.Blow(landed, blocking, damage, before, after);
        if (!Settings.FightSounds || !FightLogic.Blocked(landed, blocking, damage, before, after)) return;
        Fmod.Stop(_blocked); // the file may be long: the next block starts it afresh
        _blocked = Cues.Play2D(Cues.Cue.Blocked, 0.5f);
    }

    private static void Enemies(float now)
    {
        var list = CharacterManager.enemies;
        if (list == null) return;
        // The game takes the dead off its list, so the ones seen alive are kept here.
        for (var i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (e == null || _tracks.ContainsKey(e.Pointer) || !e.isActiveAndEnabled || e.IsDead()) continue;
            _tracks[e.Pointer] = new Track { Enemy = e, At = e.transform.position, Down = e.IsKnockedDown };
        }

        Track behind = null;
        var nearest = float.MaxValue;
        var fresh = false;
        _gone.Clear();
        foreach (var (id, t) in _tracks)
        {
            if (t.Enemy == null) { _gone.Add(id); continue; } // cleared away, for example between arena fights
            var dead = t.Enemy.IsDead();
            if (!dead) t.At = t.Enemy.transform.position;
            if (!Game.Frame(t.At, out var r, out var f, out var up)) return;
            var dist = Mathf.Sqrt(r * r + f * f);
            var down = !dead && t.Enemy.IsKnockedDown;

            var change = FightLogic.Fate(t.Down, down, dead);
            t.Down = down;
            if (change == FightLogic.Change.Killed)
            {
                _gone.Add(id);
                if (dist <= KillRange) Cues.Play(Cues.Cue.Kill, Louder(Spatial.Place(r, f, KillRange), 0.8f));
                if (dist <= KillRange) Log.Debug("Fight", $"{EnemyRadar.TypeName(t.Enemy)} dead at {dist:0.0} m");
                continue;
            }
            if (change != FightLogic.Change.None && dist <= FallRange && now >= _nextFall && EnemyRadar.Hostile(t.Enemy))
            {
                _nextFall = now + 0.1f;
                Log.Debug("Fight", $"{EnemyRadar.TypeName(t.Enemy)} {change} at {dist:0.0} m");
                Cues.Play(change == FightLogic.Change.Down ? Cues.Cue.Down : Cues.Cue.GetUp,
                          Louder(Spatial.Place(r, f, FallRange), 0.5f));
            }

            var was = t.Behind;
            t.Behind = !down && Mathf.Abs(up) < 2.5f && FightLogic.Behind(was, r, f) && EnemyRadar.Hostile(t.Enemy);
            if (!t.Behind) continue;
            fresh |= !was;
            if (dist < nearest) { nearest = dist; behind = t; }
        }
        foreach (var id in _gone) _tracks.Remove(id);

        // Soon for someone new, then a reminder while anyone stays there.
        if (behind == null || now - _lastBehind < (fresh ? 0.6f : 1.8f)) return;
        _lastBehind = now;
        Log.Debug("Fight", $"{EnemyRadar.TypeName(behind.Enemy)} behind at {nearest:0.0} m");
        if (Game.Frame(behind.At, out var right, out var fwd, out _))
        {
            // Not Spatial.Place: it lowers what is behind, and this sound already says "behind".
            var len = Mathf.Max(0.1f, Mathf.Sqrt(right * right + fwd * fwd));
            Cues.Play(Cues.Cue.Behind, new Placement(Mathf.Clamp(right / len, -1f, 1f), 0.6f, 1f));
        }
    }

    private static Placement Louder(Placement p, float by) => new(p.Pan, p.Volume * by, p.Pitch);

    private static void Held(PTTRPlayer p)
    {
        var gun = p.weaponAttack?.currentWeapon?.TryCast<WeaponGun>();
        if (gun == null || !gun.IsGun() || gun.unlimitedAmmo) { _gun = IntPtr.Zero; return; }
        if (gun.Pointer == _gun && _shots > 0 && gun.ammo <= 0) Cues.Play2D(Cues.Cue.Empty, 0.7f);
        _gun = gun.Pointer;
        _shots = gun.ammo;
    }

    // ---- the U key -----------------------------------------------------------------------------------------

    public static void Say()
    {
        var p = Game.Player;
        if (p == null) return;
        var parts = new List<string> { Weapon(p) };
        var shield = p.weaponAttack?.currentShield;
        if (shield != null) parts.Add(FightLogic.Weapon(TextClean.ThingName(shield.gameObject.name), null, false, Wear(shield), false));

        var powers = new List<(string, float)>();
        var all = p.playerClassObj?.powers;
        if (all != null)
            foreach (var x in all)
                if (x != null) powers.Add((TextClean.Clean(x.NameTranslated), x.powerRequirement));
        parts.Add(FightLogic.Power(p.power, powers));
        parts.Add(string.Format(Strings.Stamina, FightLogic.Percent(p.kickCooldown)));
        Speech.Say(string.Join(". ", parts));
    }

    private static string Weapon(PTTRPlayer p)
    {
        var w = p.weaponAttack?.currentWeapon;
        if (w == null) return FightLogic.Weapon(null, null, false, 0f, false);
        var gun = w.TryCast<WeaponGun>();
        var isGun = gun != null && gun.IsGun();
        return FightLogic.Weapon(TextClean.ThingName(w.gameObject.name), isGun ? Math.Max(0, gun.ammo) : null,
                                 isGun && gun.unlimitedAmmo, Wear(w), w.unbreakable);
    }

    private static float Wear(WeaponBase w) => w.weaponHealth > 0f ? w.GetHealth() / w.weaponHealth : 1f;

    public static void SayLeft()
    {
        var list = CharacterManager.enemies;
        int hostile = 0, down = 0, neutral = 0;
        for (var i = 0; list != null && i < list.Count; i++)
        {
            var e = list[i];
            if (e == null || !e.isActiveAndEnabled || e.IsDead()) continue;
            if (EnemyRadar.Hostile(e)) { hostile++; if (e.IsDown()) down++; }
            else if (e.CurrentPlayerRelation == Enemy.PlayerRelation.Neutral) neutral++;
        }
        Speech.Say(FightLogic.Left(hostile, down, neutral));
    }
}
