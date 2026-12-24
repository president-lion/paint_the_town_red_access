using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// The mod's own arena challenges, listed after the game's in the arena's challenge selector
/// (FinalMenuArena.challengeScroller): "the blind brawler's blunder" and "the 1 vs 1 man".
///
/// The scroller's Labels setter copies the list into originalLabels, which SetTranslations
/// translates again on a language change, so the two names stay. Picking one of them:
///   ChallengeOption.Setup reads Arena.NumFightsInChallenge[index] (out of range for ours): skipped,
///   the header just names the mode.
///   FinalMenuArena.LateUpdate shows the Steam leaderboard GetLeaderboardNameForArenaChallenge(index + 1):
///   skipped for ours, so no lookup of a board that does not exist.
///   FinalMenuArena.Play sets Arena.CurrentChallengeIndex from the scroller and loads "Arena", whose
///   Start calls GetChallenge(index) on the real list. For ours Play runs with the index of challenge 1
///   (restored afterwards) and Current says which mode; Arena.StartChallenge is then given the mode's
///   own challenge (BrawlersBlunder, Duel). Picking a real challenge or endless mode clears Current.
/// While a mode's challenge runs, nothing reaches the real challenge's stats, leaderboard or
/// achievements (Running, see BrawlersBlunder).
/// </summary>
internal static class ArenaModes
{
    public enum Mode { None, Blunder, Duel }

    private static readonly string[] Names = { Strings.BlunderName, Strings.DuelName };

    public static Mode Current { get; private set; }

    /// <summary>A mode's challenge is being played: real stats stay untouched.</summary>
    public static bool Running { get; set; }

    private static FinalMenuArena _menu;
    private static int _realCount;
    private static float _nextLook;
    private static int _savedIndex = -1;
    private static readonly Dictionary<IntPtr, int> _extended = new();

    public static void OnSceneLoaded()
    {
        _menu = null;
        _nextLook = 0f;
        _extended.Clear(); // menu objects are new after a load
        Running = false;
    }

    /// <summary>In the menus: adds the two names to the challenge list once it exists.</summary>
    public static void Tick()
    {
        if (Game.InPlay || Time.unscaledTime < _nextLook) return;
        _nextLook = Time.unscaledTime + 1f;
        if (_menu == null) _menu = UnityEngine.Object.FindObjectOfType<FinalMenuArena>();
        var sc = _menu?.challengeScroller;
        var labels = sc?.labels;
        if (labels == null || labels.Length == 0) return;
        // Once per scroller object: the setter translates and may upper-case the names, so they can't be
        // looked for reliably (the first build appended them every second).
        if (_extended.TryGetValue(sc.Pointer, out var real)) { _realCount = real; return; }
        _realCount = labels.Length;
        _extended[sc.Pointer] = _realCount;
        var all = new Il2CppStringArray(_realCount + Names.Length);
        for (var i = 0; i < _realCount; i++) all[i] = labels[i];
        for (var i = 0; i < Names.Length; i++) all[_realCount + i] = Names[i];
        sc.Labels = all;
        Log.Info("Arena", $"challenge list: {_realCount} of the game's, then {string.Join(", ", Names)}");
    }

    private static float _nextHostile;
    private const int SpecialFriendlyFaction = 26; // CharacterManager.SpecialFriendlyFaction

    /// <summary>
    /// In a mod challenge nobody is on your side. Enemy.CurrentPlayerRelation is
    /// CharacterManager.FactionRelations[faction] (or the enemy's own playerRelation when faction is
    /// below 0); ResetPlayerRelations leaves faction 26 Friendly. Anyone not Angry is made Angry.
    /// </summary>
    public static void KeepHostile()
    {
        if (!Running) return;
        var list = CharacterManager.enemies;
        if (list == null) return;
        // Arena.Update counts a living enemy of SpecialFriendlyFaction (26) as dead. With such an opponent it
        // decided every frame that everyone was dead: StopCombat and GameManager.ArenaEnd, so you could not
        // move and the opponent never fought (18:02 log: arenaEnd True, combatStarted True, 15 s into the fight).
        // Move them to faction 0 (Angry after ResetPlayerRelations) at once, every frame, entrance or not.
        foreach (var e in list)
            if (e != null && !e.IsDead() && e.faction == SpecialFriendlyFaction)
            {
                e.faction = 0;
                Log.Info("Arena", $"{e.gameObject.name} was in the friendly faction: moved to faction 0");
            }
        // Making anyone else angry waits for the entrance to end, so nobody hits you while you are held still.
        if (!Game.InPlay || !Arena.CombatStarted || Time.unscaledTime < _nextHostile) return;
        _nextHostile = Time.unscaledTime + 0.5f;
        var rel = CharacterManager.FactionRelations;
        foreach (var e in list)
        {
            if (e == null || e.IsDead() || e.CurrentPlayerRelation == Enemy.PlayerRelation.Angry) continue;
            var f = e.faction;
            Log.Info("Arena", $"{e.gameObject.name} was {e.CurrentPlayerRelation} (faction {f}): made angry");
            if (f >= 0 && rel != null && f < rel.Length) rel[f] = Enemy.PlayerRelation.Angry;
            else e.playerRelation = Enemy.PlayerRelation.Angry;
            EnemyManager.RequiresRelationIconUpdate = true;
        }
    }

    /// <summary>The mod mode an index of the challenge scroller stands for, or None for the game's own.</summary>
    private static Mode ModeAt(int index) =>
        _realCount <= 0 || index < _realCount ? Mode.None : (Mode)(index - _realCount + 1);

    private static Mode Selected()
    {
        var m = _menu;
        if (m == null || m.modeScroller == null || m.modeScroller.index != 0 || m.challengeScroller == null) return Mode.None;
        return ModeAt(m.challengeScroller.index);
    }

    [HarmonyPatch(typeof(ChallengeOption), nameof(ChallengeOption.Setup))]
    private static class Details
    {
        private static bool Prefix(ChallengeOption __instance)
        {
            var mode = ModeAt(__instance.challengeIndex);
            if (mode == Mode.None) return true;
            if (__instance.headerText != null) __instance.headerText.text = Names[(int)mode - 1].ToUpperInvariant();
            if (__instance.bestTimeTextTMP != null) __instance.bestTimeTextTMP.enabled = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(FinalMenuLeaderboardUI), nameof(FinalMenuLeaderboardUI.ShowLeaderboardType))]
    private static class NoBoard
    {
        private static bool Prefix() => Selected() == Mode.None;
    }

    /// <summary>The level select (multiplayer and others) can start an arena challenge too: that is always the game's own.</summary>
    [HarmonyPatch(typeof(FinalMenuAnyLevelSelect), nameof(FinalMenuAnyLevelSelect.LoadLevel))]
    private static class OtherStart
    {
        private static void Prefix() => Current = Mode.None;
    }

    [HarmonyPatch(typeof(FinalMenuArena), nameof(FinalMenuArena.Play))]
    private static class Play
    {
        private static void Prefix(FinalMenuArena __instance)
        {
            _menu = __instance;
            Current = Selected();
            _savedIndex = -1;
            if (Current == Mode.None) return;
            _savedIndex = __instance.challengeScroller.index;
            __instance.challengeScroller.index = 0; // the game loads challenge 1; StartChallenge gets ours instead
            Log.Info("Arena", $"starting {Current}");
        }

        private static void Postfix(FinalMenuArena __instance)
        {
            if (_savedIndex < 0 || __instance.challengeScroller == null) return;
            __instance.challengeScroller.index = _savedIndex;
            _savedIndex = -1;
        }
    }
}
