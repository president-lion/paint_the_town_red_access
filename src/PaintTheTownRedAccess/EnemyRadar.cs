using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// A sound for each nearby hostile enemy, placed by direction (pan, and lower pitch when
/// behind) and distance (volume, and quicker repeats when close). An enemy that starts an
/// attack on you plays a distinct warning sound at its position, so you know when to block.
/// Hostile = targeting the player (Enemy.IsFightingPlayer) or relation Angry. Enemies on the
/// ground (IsDown) stay quiet. Only the nearest few knock, so a crowd does not turn into noise.
/// </summary>
internal static class EnemyRadar
{
    private const int MaxVoices = 4;

    private sealed class Track
    {
        public float NextPing;
        public bool WasAttacking;
    }

    private sealed class Seen
    {
        public Enemy Enemy;
        public float Right, Forward, Dist;
        public bool Fighting;
    }

    private static readonly Dictionary<int, Track> _tracks = new();
    private static readonly List<Seen> _seen = new();
    private static float _nextLog;

    public static void OnSceneLoaded() { _tracks.Clear(); _hitsOf.Clear(); }

    public static void Toggle()
    {
        Settings.Radar = !Settings.Radar;
        Speech.Say(Settings.Radar ? Strings.RadarOn : Strings.RadarOff);
    }

    /// <summary>
    /// Who someone is. Monsters by Enemy.Type ("tentacle mutant"); people by the game's own appearance
    /// (Enemy.eAppearance: "biker", "disco boss", "Blackbeard"), marked big, muscle, peg leg or hook hand
    /// from their type; "person" when the look has no name.
    /// </summary>
    public static string TypeName(Enemy e)
    {
        var type = e.thisEnemyType;
        var human = type is Enemy.Type.Normal or Enemy.Type.BigGuy or Enemy.Type.Muscles
            or Enemy.Type.PegLeg or Enemy.Type.HookHand or Enemy.Type.BeneathHuman;
        if (!human) return TextClean.ThingName(type.ToString());
        var who = EnemyNames.ForAppearance(e.eAppearance.ToString());
        if (who == null) return type == Enemy.Type.Normal ? Strings.Person : TextClean.ThingName(type.ToString());
        return type switch
        {
            Enemy.Type.BigGuy when !who.Contains("big") && !who.Contains("boss") && !who.StartsWith("Blackbeard") => string.Format(Strings.WhoBig, who),
            Enemy.Type.Muscles when !who.Contains("muscle") => string.Format(Strings.WhoMuscle, who),
            Enemy.Type.PegLeg => string.Format(Strings.WhoPegLeg, who),
            Enemy.Type.HookHand => string.Format(Strings.WhoHookHand, who),
            _ => who,
        };
    }

    /// <summary>The type name and what is in its hands: "person wielding sword and wooden shield".</summary>
    public static string Described(Enemy e)
    {
        var w = e.weapon;
        var sh = e.shield;
        return FightLogic.Armed(TypeName(e),
            w != null ? TextClean.ThingName(w.gameObject.name) : null,
            sh != null ? TextClean.ThingName(sh.gameObject.name) : null);
    }

    // ---- How hard someone hits: learned from their blows (CombatLog), so an attack that is starting can
    //      warn when blocking will not save you ----

    private static readonly Dictionary<IntPtr, float> _hitsOf = new();
    private static readonly Dictionary<string, float> _hitsOfKind = new();

    private static string KindKey(Enemy e) => TypeName(e) + "|" + (e.weapon != null ? e.weapon.gameObject.name : "");

    /// <summary>From CombatLog: the damage of a blow this enemy aimed at you.</summary>
    public static void Learn(Enemy e, float damage)
    {
        if (e == null || damage <= 0f) return;
        if (!_hitsOf.TryGetValue(e.Pointer, out var d) || damage > d) _hitsOf[e.Pointer] = damage;
        var k = KindKey(e);
        if (!_hitsOfKind.TryGetValue(k, out d) || damage > d) _hitsOfKind[k] = damage;
    }

    /// <summary>
    /// The blow expected from this enemy: their own hardest so far, else the hardest from the same kind
    /// with the same weapon, else for big guys 1.35 (logged: 1.35 and 1.5, each emptying full health
    /// through a block); 0 when unknown.
    /// </summary>
    private static float Expected(Enemy e)
    {
        if (_hitsOf.TryGetValue(e.Pointer, out var d)) return d;
        if (_hitsOfKind.TryGetValue(KindKey(e), out d)) return d;
        return e.thisEnemyType == Enemy.Type.BigGuy ? 1.35f : 0f;
    }

    private static Cues.Cue AttackCue(Enemy e)
    {
        try
        {
            var p = Game.Player;
            if (p == null) return Cues.Cue.Attack;
            var wa = p.weaponAttack;
            var guard = wa?.currentShield != null ? wa.currentShield.blockStrength
                      : wa?.currentWeapon != null ? wa.currentWeapon.blockStrength : 1f;
            var danger = FightLogic.Danger(Expected(e), guard, p.health);
            if (danger == FightLogic.Swing.Normal) return Cues.Cue.Attack;
            Log.Info("Fight", $"{danger} swing from {TypeName(e)}: expected {Expected(e):0.00}, guard {guard:0.00}, health {p.health:0.00}");
            return danger == FightLogic.Swing.Lethal ? Cues.Cue.AttackLethal : Cues.Cue.AttackHeavy;
        }
        catch { return Cues.Cue.Attack; }
    }

    public static bool Hostile(Enemy e) =>
        e.IsFightingPlayer() || e.CurrentPlayerRelation == Enemy.PlayerRelation.Angry;

    // The game's own getter: enemies with a faction take their relation from
    // CharacterManager.FactionRelations; the playerRelation field is only used without one
    // (get_CurrentPlayerRelation, disassembled). Reading the field made every bar patron "angry".

    public static void Tick()
    {
        if (!Settings.Radar || !Game.InPlay) return;
        var list = CharacterManager.enemies;
        if (list == null) return;

        var range = Settings.RadarRange;
        var now = Time.unscaledTime;
        _seen.Clear();
        if (_tracks.Count > 256) _tracks.Clear(); // long Beneath runs: forget enemies long gone
        int angry = 0, neutral = 0, friendly = 0;
        for (var i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (e == null || !e.isActiveAndEnabled || e.IsDead()) continue;
            var rel = e.CurrentPlayerRelation;
            if (rel == Enemy.PlayerRelation.Angry) angry++;
            else if (rel == Enemy.PlayerRelation.Neutral) neutral++;
            else friendly++;
            if (!Hostile(e)) continue;
            if (!Game.Frame(e.transform.position, out var r, out var f, out _)) return;
            var dist = Mathf.Sqrt(r * r + f * f);
            if (dist > range) continue;
            _seen.Add(new Seen { Enemy = e, Right = r, Forward = f, Dist = dist, Fighting = e.IsFightingPlayer() });
        }
        _seen.Sort((a, b) => a.Dist.CompareTo(b.Dist));

        if (Settings.DebugLog && now >= _nextLog)
        {
            _nextLog = now + 5f;
            Log.Info("Radar", $"enemies {list.Count}: angry {angry}, neutral {neutral}, friendly {friendly}; in range {_seen.Count}");
        }

        var voices = 0; // only standing enemies use up the voices
        for (var i = 0; i < _seen.Count; i++)
        {
            var s = _seen[i];
            var id = s.Enemy.GetInstanceID();
            if (!_tracks.TryGetValue(id, out var t)) _tracks[id] = t = new Track { NextPing = now + 0.05f * i };
            var place = Spatial.Place(s.Right, s.Forward, range);

            // Attack warning: the moment an enemy that is after you starts an attack.
            var attacking = s.Fighting && s.Enemy.IsAttacking();
            if (attacking && !t.WasAttacking) Cues.Play(AttackCue(s.Enemy), place);
            t.WasAttacking = attacking;

            if (s.Enemy.IsDown() || voices++ >= MaxVoices || now < t.NextPing) continue;
            t.NextPing = now + Spatial.PingInterval(s.Dist, range);
            Cues.Play(Cues.Cue.Enemy, place);
        }
    }
}
