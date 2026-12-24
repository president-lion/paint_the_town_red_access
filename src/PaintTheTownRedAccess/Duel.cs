using HarmonyLib;
using Il2Cpp;
using UnityEngine;
using Il2CppList = Il2CppSystem.Collections.Generic;

namespace PaintTheTownRedAccess;

/// <summary>
/// "The 1 vs 1 man" (ArenaModes): an endless duel. One ordinary enemy at a time, armed with a random
/// weapon from the real challenges; you get a random weapon in your hand at the start of every fight
/// and again whenever the one you hold breaks. Between fights your weapon and everything on the floor
/// are taken away.
///
/// Endless on the arena's own fight flow: the challenge has three fights. When the enemy is dead
/// Arena.Update calls EndWave; the duel skips it (no cleanup, result panel or "next wave" button),
/// moves CurrentFightIndex back from 1 to 0, hands you a new weapon and then calls BeginNextWave, so the next fight is
/// always fights[1], rebuilt each time with a fresh enemy and your current spot as the start; the
/// third is never reached. When you die EndWave runs as usual, and the score is read out
/// (DuelScore) and the best kept in duel_best.txt.
/// </summary>
internal static class Duel
{
    private const float RunningSpeed = 4.5f;

    private static readonly System.Random _rnd = new();
    private static readonly List<WeaponInfo> _weapons = new();
    private static Arena.Challenge _challenge;
    private static DuelScore _score = new();
    private static bool _active;
    private static float _giveAt = -1f, _pendingUntil = -1f, _quietUntil, _nextAt = -1f, _nextLatest;
    private static Vector3 _pending, _lastPos;
    private static float _speed, _lastHit;
    private static float? _lastHitDamage;
    private static float _throwAt = -100f;
    private static Vector3 _throwFrom;
    private static IntPtr _thrownW;
    private static float _emptySince = -1f, _sentAt = -1f, _watchFrom = -1f, _stallRefAt = -1f;
    private static Vector3 _stallRef;
    private static int _bestAtStart;
    private static float? _thrownDamage;
    private static readonly HashSet<IntPtr> _before = new();
    private static readonly List<float> _sweeps = new();
    private static readonly HashSet<IntPtr> _counted = new();
    private static WeaponInfo _given;
    private static string _givenName;
    private static float _verifyAt = -1f;
    private static int _tries;

    private static string BestFile => Path.Combine(Log.Dir, "duel_best.txt");

    public static void OnSceneLoaded()
    {
        if (_active) Finish(); // left in the middle (restart, quit)
        _giveAt = _pendingUntil = _verifyAt = _nextAt = _sentAt = _watchFrom = -1f;
        _sweeps.Clear();
        _tries = 0;
    }

    /// <summary>The challenge for Arena.StartChallenge: three one-enemy fights.</summary>
    public static Arena.Challenge Build(Arena arena)
    {
        if (!Collect(arena)) return null;

        var c = new Arena.Challenge { environmentMode = _rnd.Next(2), fights = new Il2CppList.List<Arena.Challenge.Fight>() };
        for (var i = 0; i < 3; i++) c.fights.Add(NewFight(c.environmentMode, 0));
        _challenge = c;
        _score = new DuelScore();
        _bestAtStart = ReadBest();
        _counted.Clear();
        _active = true;
        _lastHitDamage = null;
        _giveAt = Time.unscaledTime + 3f;
        Speech.Say(Strings.DuelStart, interrupt: false);
        Log.Info("Duel", "started");
        return c;
    }

    // ---- Who you fight: every human from the game's real challenges, by kind, and their weapons ranked ----

    private static readonly Dictionary<DuelTiers.Kind, List<Arena.ChallengeEnemy>> _byKind = new();
    private static readonly List<WeaponInfo> _ranked = new();   // one per weapon type, weakest first
    private static readonly List<WeaponInfo> _shields = new();
    private static readonly Dictionary<short, float> _damage = new();
    private static string DamageFile => Path.Combine(Log.Dir, "duel_weapons.txt");

    /// <summary>
    /// The kind of person a challenge entry is, or null for monsters (friendliness: ArenaModes.KeepHostile).
    /// </summary>
    private static DuelTiers.Kind? KindOf(Arena.ChallengeEnemy e)
    {
        var et = e.enemyType;
        if (et != Enemy.Type.Normal && et != Enemy.Type.BigGuy && et != Enemy.Type.Muscles
            && et != Enemy.Type.PegLeg && et != Enemy.Type.HookHand) return null;
        switch (e.type)
        {
            case Arena.ChallengeEnemy.Type.BikerBoss: case Arena.ChallengeEnemy.Type.DiscoBoss:
            case Arena.ChallengeEnemy.Type.PirateCaptain: case Arena.ChallengeEnemy.Type.DarkPirate:
            case Arena.ChallengeEnemy.Type.Blackbeard:
                return DuelTiers.Kind.Boss;
        }
        if (et == Enemy.Type.BigGuy || et == Enemy.Type.Muscles || e.bodyType != Enemy.BodyType.Normal
            || e.type is Arena.ChallengeEnemy.Type.MusclePrisoner or Arena.ChallengeEnemy.Type.BigPrisoner
                or Arena.ChallengeEnemy.Type.PrisonRiotGuard)
            return DuelTiers.Kind.Big;
        if (et == Enemy.Type.PegLeg || et == Enemy.Type.HookHand) return DuelTiers.Kind.Odd;
        if (e.type is Arena.ChallengeEnemy.Type.Boxer or Arena.ChallengeEnemy.Type.DiscoBouncer
            or Arena.ChallengeEnemy.Type.PrisonGuard) return DuelTiers.Kind.Guard;
        return DuelTiers.Kind.Ordinary;
    }

    private static bool Collect(Arena arena)
    {
        _byKind.Clear(); _ranked.Clear(); _shields.Clear(); _weapons.Clear();
        foreach (DuelTiers.Kind k in Enum.GetValues(typeof(DuelTiers.Kind))) _byKind[k] = new();
        var seen = new HashSet<IntPtr>();
        var weaponIds = new HashSet<short>();
        var shieldIds = new HashSet<short>();
        void AddWeapon(WeaponInfo w)
        {
            if (w == null || w.assetRef == null) return;
            if (w.isShield) { if (shieldIds.Add(w.shieldTypeID)) _shields.Add(w); }
            else if (weaponIds.Add(w.weaponTypeID)) _weapons.Add(w);
        }
        foreach (var set in new[] { arena.challenges, arena.arenaChallenges })
        {
            if (set == null) continue;
            foreach (var ac in set)
            {
                if (ac == null || ac.challenge == null || !seen.Add(ac.challenge.Pointer)) continue;
                foreach (var fight in ac.challenge.fights)
                {
                    if (fight == null) continue;
                    if (fight.enemies != null)
                        foreach (var e in fight.enemies)
                        {
                            if (e == null) continue;
                            AddWeapon(e.weaponInfo);
                            AddWeapon(e.shieldInfo);
                            if (KindOf(e) is { } k) _byKind[k].Add(e);
                        }
                    if (fight.weapons != null)
                        foreach (var w in fight.weapons) AddWeapon(w?.weaponInfo);
                }
            }
        }
        if (_byKind[DuelTiers.Kind.Ordinary].Count == 0 || _weapons.Count == 0)
        {
            Log.Error("Duel", $"nothing to build from: {_byKind[DuelTiers.Kind.Ordinary].Count} ordinary people, {_weapons.Count} weapons");
            return false;
        }
        Rank();
        Log.Info("Duel", "people: " + string.Join(", ", _byKind.Select(kv => $"{kv.Value.Count} {kv.Key}")) +
                         $"; {_ranked.Count} weapon types, {_shields.Count} shields");
        return true;
    }

    /// <summary>
    /// Weapons sorted by the prefab's WeaponBase.maxDamage. Known values come from duel_weapons.txt
    /// (filled whenever a weapon is seen); unknown ones are loaded once from their asset.
    /// </summary>
    private static void Rank()
    {
        LoadDamage();
        var loaded = 0;
        foreach (var w in _weapons)
        {
            if (_damage.ContainsKey(w.weaponTypeID)) continue;
            try
            {
                var go = w.assetRef.LoadAssetAsync<GameObject>().WaitForCompletion();
                var wb = go != null ? go.GetComponentInChildren<WeaponBase>(true) : null;
                if (wb != null) { _damage[w.weaponTypeID] = wb.maxDamage; loaded++; }
            }
            catch (Exception ex) { Log.Once("DuelRank", ex); }
        }
        _ranked.AddRange(_weapons.OrderBy(w => _damage.TryGetValue(w.weaponTypeID, out var d) ? d : 0.6f));
        if (loaded > 0) SaveDamage();
        Log.Info("Duel", $"weapons ranked ({loaded} loaded): " +
                         string.Join(", ", _ranked.Select(w => $"{w.name} {(_damage.TryGetValue(w.weaponTypeID, out var d) ? d.ToString("0.00") : "?")}")));
    }

    private static void LoadDamage()
    {
        try
        {
            if (!File.Exists(DamageFile)) return;
            foreach (var line in File.ReadAllLines(DamageFile))
            {
                var f = line.Split('\t');
                if (f.Length >= 2 && short.TryParse(f[0], out var id)
                    && float.TryParse(f[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d))
                    _damage[id] = d;
            }
        }
        catch (Exception ex) { Log.Once("DuelDamageLoad", ex); }
    }

    private static void SaveDamage()
    {
        try
        {
            File.WriteAllLines(DamageFile, _damage.Select(kv =>
                $"{kv.Key}\t{kv.Value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)}"));
        }
        catch (Exception ex) { Log.Once("DuelDamageSave", ex); }
    }

    private static WeaponInfo WeaponFor(DuelTiers.Tier t)
    {
        var list = _ranked.Count > 0 ? _ranked : _weapons;
        if (t.Random) return list[_rnd.Next(list.Count)];
        var (from, to) = DuelTiers.WeaponRange(t, list.Count);
        return list[_rnd.Next(from, to + 1)];
    }

    private static Arena.Challenge.Fight NewFight(int environment, int kills)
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
        var tier = DuelTiers.For(kills);
        var kinds = tier.Kinds.Where(k => _byKind[k].Count > 0).ToList();
        if (kinds.Count == 0) kinds.Add(DuelTiers.Kind.Ordinary);
        var kind = kinds[_rnd.Next(kinds.Count)];
        var from = _byKind[kind];
        var src = from[_rnd.Next(from.Count)];
        var e = BrawlersBlunder.Copy(src);
        var weapon = WeaponFor(tier);
        e.weaponInfo = weapon;
        e.shieldInfo = null;
        if (_shields.Count > 0 && weapon.canHoldWithShield && _rnd.NextDouble() < tier.ShieldChance)
            e.shieldInfo = _shields[_rnd.Next(_shields.Count)];
        f.enemies.Add(e);
        Log.Info("Duel", $"opponent {kills + 1}: level {tier.Level}, {kind} {src.type}, {weapon.name}" +
                         (e.shieldInfo != null ? $" and {e.shieldInfo.name}" : ""));
        return f;
    }

    private static WeaponInfo RandomWeapon() => _weapons[_rnd.Next(_weapons.Count)];

    private static bool PlayerDead => Game.Player == null || Game.Player.health <= 0f || GameManager.AllDead;

    [HarmonyPatch(typeof(Arena), nameof(Arena.EndWave))]
    private static class WaveEnd
    {
        /// <summary>
        /// A kill: instead of the game's end of wave (cleanup, result panel, "next wave" button) the next
        /// fight starts through BeginNextWave (as that button would) once your new weapon is in hand. You stay where you are.
        /// </summary>
        private static bool Prefix(Arena __instance)
        {
            if (!_active || __instance.currentChallenge == null || _challenge == null
                || __instance.currentChallenge.Pointer != _challenge.Pointer) return true;
            if (PlayerDead) { Finish(); return true; }
            // Arena.Update also calls EndWave before the fight's enemy has spawned (seen after Retry:
            // "kill 1 in 0.0 s", then a second fight on top of the first). No kill without a fight.
            // Arena.Update has already called StopCombat and set ArenaEnd before EndWave: undo that when it is not a kill.
            if (Arena.WaveTime < 1f) { NotEnded(); return false; }
            // ...and also with WaveTime just past 1 s (03:22:59 "kill 2 in 1.0 s", then two people at once):
            // enemies[] still held only the last opponent, already counted. A kill needs someone new dead.
            var fresh = false;
            var arr = __instance.enemies;
            if (arr != null)
                foreach (var en in arr)
                    if (en != null && !_counted.Contains(en.Pointer) && en.IsDead()) fresh = true;
            if (!fresh) { NotEnded(); return false; }
            if (arr != null) foreach (var en in arr) if (en != null) _counted.Add(en.Pointer);
            // The old enemy may still be in the arena's list until the next fight is set up: one kill per fight.
            if (Time.unscaledTime < _quietUntil) { __instance.waveComplete = true; return false; }
            _quietUntil = Time.unscaledTime + 2f;

            _score.Kill(Arena.WaveTime, _lastHitDamage);
            Log.Info("Duel", $"kill {_score.Kills} in {Arena.WaveTime:0.0} s, weapon damage {(_lastHitDamage?.ToString("0.00") ?? "fists")}, score {_score.Total}");
            Speech.Say(string.Format(Strings.DuelKill, _score.Kills), interrupt: false);
            SaveBest();
            if (Arena.CurrentFightIndex >= 1) Arena.CurrentFightIndex = 0;
            var next = NewFight(_challenge.environmentMode, _score.Kills);
            var was = DuelTiers.For(_score.Kills - 1).Level;
            var now = DuelTiers.For(_score.Kills);
            if (now.Level != was)
                Speech.Say(now.Random ? Strings.DuelAnything : Strings.DuelTougher, interrupt: false);
            var p = Game.Player;
            if (p != null)
            {
                next.playerStartPosition = p.transform.position;
                var fwd = Game.View != null ? Game.View.forward : p.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude > 1e-4f) next.playerStartRotation = Quaternion.LookRotation(fwd);
            }
            // The new opponent starts across the arena from you, not wherever the ring put them
            // (03:53 one appeared 3 m away, the fight never began and you were stuck).
            if (p != null && next.enemies.Count > 0)
            {
                var away = -p.transform.position; away.y = 0f;
                if (away.sqrMagnitude < 1f) away = Vector3.forward;
                var spot = away.normalized * 15f;
                next.enemies[0].position = spot;
                next.enemies[0].rotation = Quaternion.LookRotation(-spot);
            }
            _challenge.fights[1] = next;
            _verifyAt = _pendingUntil = -1f; // a gift arriving now is dropped below: not a bad weapon
            ClearWeapons(p);
            __instance.waveComplete = true; // Update stays out until BeginNextFight clears it
            // EndWave would clear this; the Entrances routine sets it again when the next fight really starts.
            // Left set, the stall check below could never see a stuck entrance (17:45 run: stuck 50 s).
            Arena.CombatStarted = false;
            _watchFrom = -1f;
            _sentAt = -1f; // a quick kill must not leave the entrance check running into the next gap (18:02:57)
            // The next opponent waits until the new weapon is in your hand (3 s at least, 8 s at most),
            // so you are not hit while still empty-handed or getting up.
            // The dead enemy lets go of their weapon a moment after dying: sweep again before the gift.
            _sweeps.Clear();
            _sweeps.Add(Time.unscaledTime + 0.3f);
            _sweeps.Add(Time.unscaledTime + 0.7f);
            _sweeps.Add(Time.unscaledTime + 1.1f);
            _giveAt = Time.unscaledTime + 1.3f;
            _nextAt = Time.unscaledTime + 3f;
            _nextLatest = Time.unscaledTime + 8f;
            return false;
        }
    }

    /// <summary>
    /// The end of Arena.Entrances by hand, as the game's own ForceStartWave does it: give back control,
    /// mark combat started, StartCombat (everyone angry), black bars out, and let the opponent move and
    /// avoid. An opponent still standing in the gate tunnel (gates at 21.7 to 31 m) is brought inside.
    /// </summary>
    private static void ForceStart(Arena arena, string why, bool bringClose)
    {
        Log.Info("Duel", $"{why}: timeScale {Time.timeScale:0.00}, desired {TimeScaleManager.DesiredTimeScale:0.00}, " +
                         $"canControl {PTTRPlayer.CanControl}, uiStop {PTTRPlayer.UIPreventingMovement}, " +
                         $"combatStarted {Arena.CombatStarted}, arenaEnd {GameManager.ArenaEnd}, waveTime {Arena.WaveTime:0.0}");
        var where = "";
        try
        {
            if (TimeScaleManager.DesiredTimeScale < 1f) TimeScaleManager.DesiredTimeScale = 1f;
            PTTRPlayer.UIPreventingMovement = false;
            GameManager.ArenaEnd = false;
            PTTRPlayer.CanControl = true;
            Arena.CombatStarted = true;
            EntityManager.StartCombat();
            UnityEngine.Object.FindObjectOfType<ArenaChallengeIcons>()?.BlackBarsOut();
            var arr = arena.enemies;
            if (arr != null)
                foreach (var en in arr)
                {
                    if (en == null || en.IsDead()) continue;
                    en.DoAvoidance = true;
                    if (en.navMeshAgent != null) en.navMeshAgent.applyGravity = true;
                    var pos = en.transform.position;
                    var flat = new Vector3(pos.x, 0f, pos.z);
                    where = $"opponent at {flat.magnitude:0.0} m from the centre";
                    var me = Game.Player != null ? Game.Player.transform.position : Vector3.zero;
                    var off = pos - me; off.y = 0f;
                    where += $", {off.magnitude:0.0} m from you, avoidance {en.DoAvoidance}, relation {en.CurrentPlayerRelation}";
                    if (bringClose && off.magnitude > 8f)
                    {
                        en.Teleport(new Vector3(me.x, pos.y, me.z) + off.normalized * 6f, true);
                        where += ", brought to 6 m";
                    }
                    else if (flat.magnitude > 18f)
                    {
                        en.Teleport(flat.normalized * 12f + Vector3.up * pos.y, true);
                        where += ", brought inside";
                    }
                }
        }
        catch (Exception ex) { Log.Error("Duel", "force start: " + ex.Message); }
        Log.Info("Duel", "started it; " + where);
    }

    /// <summary>
    /// Stall check for the whole fight, not just its entrance (17:57 run: entrance finished, then you and
    /// the opponent 17 m away both stood still for good). An opponent more than 4 m from you who has not
    /// moved 0.75 m in 8 s is stuck: start the fight again by hand and bring them closer.
    /// </summary>
    private static void WatchStall(float now, PTTRPlayer p)
    {
        if (_watchFrom < 0f || now < _watchFrom || p == null || PlayerDead || Arena.Instance == null) return;
        Enemy foe = null;
        var arr = Arena.Instance.enemies;
        if (arr != null) foreach (var en in arr) if (en != null && !en.IsDead()) { foe = en; break; }
        if (foe == null) { _stallRefAt = -1f; return; }
        var pos = foe.transform.position;
        var gap = pos - p.transform.position; gap.y = 0f;
        if (gap.magnitude < 4f || _stallRefAt < 0f || (pos - _stallRef).magnitude > 0.75f)
        {
            _stallRef = pos; _stallRefAt = now; return;
        }
        if (now - _stallRefAt < 8f) return;
        _stallRefAt = -1f;
        ForceStart(Arena.Instance, "opponent has not moved for 8 s", true);
    }

    /// <summary>EndWave skipped as no kill: Arena.Update's StopCombat and ArenaEnd = true undone.</summary>
    private static void NotEnded()
    {
        GameManager.ArenaEnd = false;
        if (Arena.CombatStarted) EntityManager.StartCombat();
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
        if (Game.InPlay && PlayerDead) { Finish(); return; }

        if (_sweeps.Count > 0 && now >= _sweeps[0]) { _sweeps.RemoveAt(0); ClearWeapons(null); }
        if (_verifyAt > 0f && now >= _verifyAt) Verify(p);
        if (_nextAt > 0f && now >= _nextAt && p != null
            && (p.weaponAttack?.currentWeapon != null || now >= _nextLatest))
        {
            _nextAt = -1f;
            Speech.Say(Strings.DuelNext, interrupt: false);
            Log.Info("Duel", "next opponent coming");
            Arena.Instance?.BeginNextWave();
            _sentAt = now;
        }
        // Arena.CombatStarted is set at the end of the Entrances routine (you are frozen and the opponent
        // walks in through a gate; about 10 s). If it never comes, finish the entrance ourselves.
        if (_sentAt > 0f && now - _sentAt > 16f)
        {
            _sentAt = -1f;
            _watchFrom = now;
            _stallRefAt = -1f;
            if (!Arena.CombatStarted && Arena.Instance != null)
                ForceStart(Arena.Instance, "the fight had not started after 16 s", false);
        }
        WatchStall(now, p);
        // Empty hands for any other reason (knocked out of your hand when a block breaks, dropped):
        // 03:37 a flaming gladius vanished with no break or throw and the last minute was fists.
        if (p != null && Game.InPlay && !PlayerDead && _giveAt < 0f && _pendingUntil < 0f && _verifyAt < 0f
            && _nextAt < 0f && p.weaponAttack != null && p.weaponAttack.currentWeapon == null)
        {
            if (_emptySince < 0f) _emptySince = now;
            else if (now - _emptySince > 1.5f) { _emptySince = -1f; _giveAt = now; Log.Info("Duel", "hands empty: a new weapon"); }
        }
        else _emptySince = -1f;
        if (_giveAt > 0f && now >= _giveAt && Game.InPlay && !PlayerDead) { _giveAt = -1f; Give(p); }
        if (_pendingUntil > 0f) TakePending(p, now);
    }

    /// <summary>Drops a random weapon into your hands (picked up as soon as it exists).</summary>
    private static void Give(PTTRPlayer p)
    {
        if (p == null || p.weaponAttack?.currentWeapon != null) return;
        ClearWeapons(null); // your old weapons don't stay on the floor
        var info = RandomWeapon();
        _given = info;
        _before.Clear();
        foreach (var w in UnityEngine.Object.FindObjectsOfType<Weapon>()) if (w != null) _before.Add(w.Pointer);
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
            // Only the one just made: the player's own hidden power weapons (BigFireballWeapon) sit at the hand.
            if (w == null || w.isInShop || _before.Contains(w.Pointer) || InPlayer(w)) continue;
            var d = Vector3.Distance(w.transform.position, _pending);
            if (d < bestD) { bestD = d; best = w; }
        }
        if (best == null) return;
        _pendingUntil = -1f;
        if (p.weaponAttack?.currentWeapon != null) return; // you picked something up yourself meanwhile
        p.PickUpWeapon(best);
        _givenName = TextClean.ThingName(best.gameObject.name);
        _verifyAt = now + 0.5f;
        Log.Info("Duel", $"gave {best.gameObject.name}, maxDamage {best.maxDamage:0.00}");
        if (_given != null && !_damage.ContainsKey(_given.weaponTypeID)) { _damage[_given.weaponTypeID] = best.maxDamage; SaveDamage(); }
    }

    /// <summary>
    /// Half a second after a gift: is it really in your hand? Some entries of the challenges' weapon
    /// lists are not hand weapons (BigFireballWeapon left the player with fists); those are struck off
    /// and another is given, up to three tries.
    /// </summary>
    private static void Verify(PTTRPlayer p)
    {
        _verifyAt = -1f;
        if (p == null) return;
        if (p.weaponAttack?.currentWeapon != null)
        {
            _tries = 0;
            Speech.Say(string.Format(Strings.DuelGot, _givenName), interrupt: false);
            return;
        }
        if (_given != null)
        {
            var id = _given.weaponTypeID;
            var removed = _weapons.RemoveAll(w => w.weaponTypeID == id);
            Log.Info("Duel", $"{_givenName} did not stay in the hand: struck off ({removed} entries)");
        }
        if (++_tries <= 3 && _weapons.Count > 0) Give(p);
        else _tries = 0;
    }

    private static bool InPlayer(Component c) =>
        c.GetComponentInParent<PTTRPlayer>() != null || c.GetComponentInParent<PTTRCamera>() != null;

    /// <summary>
    /// Between fights, as the game's own end of wave does: your weapon and shield are dropped and every
    /// weapon lying about is removed, so each fight starts with a fresh gift and a clear floor.
    /// </summary>
    private static void ClearWeapons(PTTRPlayer p)
    {
        var wa = p?.weaponAttack;
        if (wa != null)
        {
            if (wa.currentWeapon != null) wa.DropWeapon(false);
            if (wa.currentShield != null) wa.DropShield(false);
        }
        var n = 0;
        foreach (var w in UnityEngine.Object.FindObjectsOfType<Weapon>())
        {
            if (w == null || InPlayer(w) || (w.held && w.wasLastHeldByThisPlayer)
                || w.GetComponentInParent<Enemy>() is { } e && !e.IsDead()) continue;
            if (_thrownW == w.Pointer && Time.unscaledTime - _throwAt < 3f) continue; // still flying at someone
            // As EndWaveRoutine does; weapons not made through Addressables (it said "cleared 22" four
            // times running) are destroyed instead.
            if (!UnityEngine.AddressableAssets.Addressables.ReleaseInstance(w.gameObject))
                UnityEngine.Object.Destroy(w.gameObject);
            n++;
        }
        if (n > 0 || p != null) Log.Info("Duel", $"cleared {n} weapons");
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
            _thrownW = w != null ? w.Pointer : IntPtr.Zero;
            // A new weapon for your hand; the thrown one is cleared once it has landed.
            _giveAt = _throwAt + 0.5f;
            _sweeps.Add(_throwAt + 3.2f);
            _sweeps.Sort();
        }
    }

    private static void Finish()
    {
        _active = false;
        var best = _bestAtStart;
        SaveBest();
        Speech.Say(_score.Summary(best));
        Log.Info("Duel", $"over: {_score.Total} ({_score.Kills} kills, speed {_score.SpeedPoints}, weapons {_score.WeaponPoints}, " +
                         $"{_score.Blocks} blocks, {_score.ThrowHits} thrown {_score.ThrowPoints}, {_score.RunningHits} running), best was {best}");
    }

    private static int ReadBest()
    {
        var best = 0;
        try { if (File.Exists(BestFile)) int.TryParse(File.ReadAllText(BestFile).Trim(), out best); } catch { }
        return best;
    }

    /// <summary>Kept after every kill too, so a run closed with the game still counts (03:53: 5536 was lost).</summary>
    private static void SaveBest()
    {
        if (_score.Total <= ReadBest()) return;
        try { File.WriteAllText(BestFile, _score.Total.ToString()); } catch (Exception ex) { Log.Error("Duel", "best not saved: " + ex.Message); }
    }
}
