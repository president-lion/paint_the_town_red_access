using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using Il2CppList = Il2CppSystem.Collections.Generic;

namespace PaintTheTownRedAccess;

/// <summary>
/// "The 1 vs 1 man" (ArenaModes): an endless duel. One ordinary enemy at a time, armed with a random
/// weapon from the real challenges; you get a random weapon in your hand at the start of every fight
/// and again whenever the one you hold breaks. Two spare weapons lie on the floor to throw.
///
/// Endless on the arena's own fight flow: the challenge has three fights. EndWave (when the enemy is
/// dead; Arena.Update calls it, also when you die) moves CurrentFightIndex back from 1 to 0, so the
/// next fight is always fights[1], which gets a fresh enemy each time; the third is never reached and
/// the challenge never counts as finished. When the game shows its result panel between fights
/// (WinLoseUI.arenaShow), BeginNextWave - what its "next wave" button calls - starts the next one
/// a second later. When you die the score is read out (DuelScore) and the best kept in duel_best.txt.
/// </summary>
internal static class Duel
{
    private const float RunningSpeed = 4.5f;

    private static readonly System.Random _rnd = new();
    private static readonly List<Arena.ChallengeEnemy> _enemies = new();
    private static readonly List<WeaponInfo> _weapons = new();
    private static Arena.Challenge _challenge;
    private static DuelScore _score = new();
    private static bool _active, _waitNext;
    private static float _panelSince = -1f, _giveAt = -1f, _pendingUntil = -1f;
    private static Vector3 _pending, _lastPos;
    private static float _speed, _lastHit;
    private static float? _lastHitDamage;
    private static float _throwAt = -100f;
    private static Vector3 _throwFrom;
    private static float? _thrownDamage;
    private static WinLoseUI _winLose;

    private static string BestFile => Path.Combine(Log.Dir, "duel_best.txt");

    public static void OnSceneLoaded()
    {
        if (_active) Finish(); // left in the middle (restart, quit)
        _winLose = null;
        _waitNext = false;
        _panelSince = _giveAt = _pendingUntil = -1f;
    }

    /// <summary>The challenge for Arena.StartChallenge: three one-enemy fights.</summary>
    public static Arena.Challenge Build(Arena arena)
    {
        _enemies.Clear();
        _weapons.Clear();
        if (!BrawlersBlunder.Pool(arena, _enemies, _weapons)) return null;
        _weapons.RemoveAll(w => w.assetRef == null);
        if (_weapons.Count == 0) return null;

        var c = new Arena.Challenge { environmentMode = _rnd.Next(2), fights = new Il2CppList.List<Arena.Challenge.Fight>() };
        for (var i = 0; i < 3; i++) c.fights.Add(NewFight(c.environmentMode));
        _challenge = c;
        _score = new DuelScore();
        _active = true;
        _waitNext = false;
        _lastHitDamage = null;
        _giveAt = Time.unscaledTime + 3f;
        Speech.Say(Strings.DuelStart, interrupt: false);
        Log.Info("Duel", "started");
        return c;
    }

    private static Arena.Challenge.Fight NewFight(int environment)
    {
        var f = new Arena.Challenge.Fight
        {
            popularity = 1f,
            environmentMode = environment,
            pickRandomPersonFirstChance = 0f,
            playerStartPosition = new Vector3(0f, 1f, 0f),
            playerStartRotation = Quaternion.identity,
            traps = new Il2CppList.List<Arena.ChallengeTrap>(),
            enemies = new Il2CppList.List<Arena.ChallengeEnemy>(),
            weapons = new Il2CppList.List<Arena.ChallengeWeapon>(),
        };
        var e = BrawlersBlunder.Copy(_enemies[_rnd.Next(_enemies.Count)]);
        e.weaponInfo = RandomWeapon();
        e.shieldInfo = null;
        f.enemies.Add(e);
        for (var i = 0; i < 2; i++)
        {
            var ang = (float)(_rnd.NextDouble() * Math.PI * 2);
            var dist = 3f + (float)_rnd.NextDouble() * 5f;
            f.weapons.Add(new Arena.ChallengeWeapon
            {
                weaponInfo = RandomWeapon(),
                position = new Vector3(Mathf.Sin(ang) * dist, 0.5f, Mathf.Cos(ang) * dist),
                rotation = Quaternion.Euler(0f, (float)_rnd.NextDouble() * 360f, 0f),
            });
        }
        return f;
    }

    private static WeaponInfo RandomWeapon() => _weapons[_rnd.Next(_weapons.Count)];

    private static bool PlayerDead => Game.Player == null || Game.Player.health <= 0f || GameManager.AllDead;

    [HarmonyPatch(typeof(Arena), nameof(Arena.EndWave))]
    private static class WaveEnd
    {
        private static void Prefix(Arena __instance)
        {
            if (!_active || __instance.currentChallenge == null || _challenge == null
                || __instance.currentChallenge.Pointer != _challenge.Pointer) return;
            if (PlayerDead) { Finish(); return; }

            _score.Kill(Arena.WaveTime, _lastHitDamage);
            Log.Info("Duel", $"kill {_score.Kills} in {Arena.WaveTime:0.0} s, weapon damage {(_lastHitDamage?.ToString("0.00") ?? "fists")}, score {_score.Total}");
            Speech.Say(string.Format(Strings.DuelKill, _score.Kills), interrupt: false);
            if (Arena.CurrentFightIndex >= 1) Arena.CurrentFightIndex = 0;
            _challenge.fights[1] = NewFight(_challenge.environmentMode);
            _waitNext = true;
            _panelSince = -1f;
        }
    }

    public static void Tick()
    {
        if (!_active) return;
        var now = Time.unscaledTime;
        var p = Game.Player;
        if (p != null)
        {
            var pos = p.transform.position;
            var d = pos - _lastPos; d.y = 0f;
            _speed = Time.deltaTime > 0f ? d.magnitude / Time.deltaTime : 0f;
            _lastPos = pos;
        }
        if (Game.InPlay && PlayerDead && !_waitNext) { Finish(); return; }

        if (_waitNext)
        {
            _winLose ??= UnityEngine.Object.FindObjectOfType<WinLoseUI>();
            if (_winLose == null || !_winLose.arenaShow) return;
            if (_panelSince < 0f) _panelSince = now;
            if (now - _panelSince < 1f) return;
            _waitNext = false;
            Arena.Instance?.BeginNextWave();
            _giveAt = now + 3f;
            Log.Info("Duel", "next opponent");
            return;
        }

        if (_giveAt > 0f && now >= _giveAt && Game.InPlay && !PlayerDead) { _giveAt = -1f; Give(p); }
        if (_pendingUntil > 0f) TakePending(p, now);
    }

    /// <summary>Drops a random weapon into your hands (picked up as soon as it exists).</summary>
    private static void Give(PTTRPlayer p)
    {
        if (p == null || p.weaponAttack?.currentWeapon != null) return;
        var info = RandomWeapon();
        var fwd = Game.View != null ? Game.View.forward : p.transform.forward;
        fwd.y = 0f;
        _pending = p.transform.position + fwd.normalized * 0.7f + Vector3.up * 1.2f;
        EntityManager.CreateWeapon(info.assetRef, _pending, Quaternion.identity, Vector3.zero);
        _pendingUntil = Time.unscaledTime + 3f;
    }

    private static void TakePending(PTTRPlayer p, float now)
    {
        if (now > _pendingUntil || p == null) { _pendingUntil = -1f; return; }
        Weapon best = null;
        var bestD = 2.5f;
        foreach (var w in UnityEngine.Object.FindObjectsOfType<Weapon>())
        {
            if (w == null || w.isInShop) continue;
            var d = Vector3.Distance(w.transform.position, _pending);
            if (d < bestD) { bestD = d; best = w; }
        }
        if (best == null) return;
        _pendingUntil = -1f;
        if (p.weaponAttack?.currentWeapon != null) return; // you picked something up yourself meanwhile
        p.PickUpWeapon(best);
        var name = TextClean.ThingName(best.gameObject.name);
        Speech.Say(string.Format(Strings.DuelGot, name), interrupt: false);
        Log.Info("Duel", $"gave {best.gameObject.name}, maxDamage {best.maxDamage:0.00}");
    }

    /// <summary>From WeaponEvents: the weapon in your hand broke.</summary>
    public static void HeldBroke()
    {
        if (_active) _giveAt = Time.unscaledTime + 0.6f;
    }

    /// <summary>From FightCues: a blow at you; a block scores.</summary>
    public static void Blow(bool landed, bool blocking, float damage, float before, float after)
    {
        if (_active && FightLogic.Blocked(landed, blocking, damage, before, after)) _score.Block();
    }

    [HarmonyPatch(typeof(PTTRPlayer), nameof(PTTRPlayer.PlayerHitItemEvaluation))]
    private static class Hit
    {
        private static void Postfix(PTTRPlayer __instance, Enemy enemy)
        {
            if (!_active) return;
            var now = Time.unscaledTime;
            if (now - _lastHit < 0.08f) return;
            _lastHit = now;
            var held = __instance.weaponAttack?.currentWeapon;
            if (held == null && now - _throwAt < 3f && enemy != null)
            {
                var to = enemy.transform.position - _throwFrom; to.y = 0f;
                _score.ThrowHit(to.magnitude);
                _lastHitDamage = _thrownDamage;
                Log.Info("Duel", $"thrown hit from {to.magnitude:0.0} m");
                return;
            }
            _lastHitDamage = held != null ? held.maxDamage : (float?)null;
            if (_speed >= RunningSpeed) _score.RunningHit();
        }
    }

    [HarmonyPatch(typeof(WeaponAttack), "ThrowWeapon")]
    private static class Throw
    {
        private static void Prefix(WeaponAttack __instance)
        {
            if (!_active || Game.Player == null) return;
            _throwAt = Time.unscaledTime;
            _throwFrom = Game.Player.transform.position;
            var w = __instance.currentWeapon;
            _thrownDamage = w != null ? w.maxDamage : (float?)null;
        }
    }

    private static void Finish()
    {
        _active = false;
        _waitNext = false;
        var best = 0;
        try { if (File.Exists(BestFile)) int.TryParse(File.ReadAllText(BestFile).Trim(), out best); } catch { }
        Speech.Say(_score.Summary(best));
        Log.Info("Duel", $"over: {_score.Total} ({_score.Kills} kills, speed {_score.SpeedPoints}, weapons {_score.WeaponPoints}, " +
                         $"{_score.Blocks} blocks, {_score.ThrowHits} thrown {_score.ThrowPoints}, {_score.RunningHits} running), best was {best}");
        if (_score.Total > best)
            try { File.WriteAllText(BestFile, _score.Total.ToString()); } catch (Exception ex) { Log.Error("Duel", "best not saved: " + ex.Message); }
    }
}
