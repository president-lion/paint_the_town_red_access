using Il2Cpp;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PaintTheTownRedAccess;

/// <summary>
/// What goes on in the Beneath and its hub. Everything is polled:
///   - the "Press E to ..." prompt. Every station, class stand, shop item, chest and the start of a
///     run shows its text through InteractUI.ShowInteract, so reading that one text covers them all.
///     A few stations show it only while you face them (dot 0.2): FaceStation turns you.
///   - what a class is good at, when you step onto its stand
///   - gold spent, and when you cannot afford something
///   - the exit opening, a pursuer coming close, a boss's health as it falls
///   - the upgrade shop: how much you have to spend, and a selected button for the arrow keys
/// I says level, gold, energy, shards, the exit and what is after you. Logs "[Beneath]".
/// </summary>
internal static class BeneathWatch
{
    private const float PursuerNear = 15f;
    private const float PursuerFar = 22f;

    private static readonly BeneathText.Falling _boss = new();
    private static readonly Dictionary<IntPtr, float> _closedSince = new();
    private static ClassSelectZone[] _stands;
    private static BeneathLevelExit[] _exits;
    private static ClassSelectZone _on;
    private static string _prompt, _pending;
    private static float _pendingSince, _promptGone, _spentUntil;
    private static float _nextSlow, _nextFind;
    private static int _gold = -1;
    private static bool _pursuerNear, _shop;

    public static void OnSceneLoaded()
    {
        _stands = null;
        _exits = null;
        _on = null;
        _prompt = _pending = null;
        _closedSince.Clear();
        _nextFind = 0f;
        _gold = -1;
        _pursuerNear = _shop = false;
        _boss.Reset();
    }

    /// <summary>The game is offering something for E right now.</summary>
    public static bool PromptShowing =>
        InteractUI.Instance != null && InteractUI.showingFrame >= Time.frameCount - 2;

    public static void Tick()
    {
        UpgradeShop();
        if (!BeneathSpots.Here || !Game.InPlay) return;
        var now = Time.unscaledTime;
        Prompt(now);
        Gold(now);
        if (now < _nextSlow) return;
        _nextSlow = now + 0.25f;
        if (now >= _nextFind)
        {
            _nextFind = now + 3f;
            _stands = BeneathSpots.Hub ? UnityEngine.Object.FindObjectsOfType<ClassSelectZone>() : null;
            _exits = BeneathSpots.Hub ? null : UnityEngine.Object.FindObjectsOfType<BeneathLevelExit>();
        }
        ClassInfo();
        ExitOpens(now);
        PursuerComes();
        BossHealth();
    }

    // ---- prompts --------------------------------------------------------------------------------

    private static string RawPrompt()
    {
        var t = InteractUI.Instance?.text;
        return t == null ? "" : t.text ?? "";
    }

    private static void Prompt(float now)
    {
        if (!PromptShowing)
        {
            // Looking past something for a moment must not make it be read again.
            if (_prompt != null && _promptGone == 0f) _promptGone = now;
            if (_prompt != null && now - _promptGone > 1.5f) _prompt = null;
            _pending = null;
            return;
        }
        _promptGone = 0f;
        var ui = InteractUI.Instance;
        var text = TextClean.Clean(RawPrompt());
        if (ui.subtext != null && ui.subtext.enabled && !string.IsNullOrWhiteSpace(ui.subtext.text))
            text += ". " + TextClean.Clean(ui.subtext.text);
        if (text.Length == 0 || text == _prompt) { _pending = null; return; }
        // Turning past a shelf shows each thing for a frame or two: say what stays.
        if (text != _pending) { _pending = text; _pendingSince = now; return; }
        if (now - _pendingSince < 0.15f) return;
        _prompt = text;
        _pending = null;
        Log.Info("Beneath", "prompt: " + text);
        Speech.Say(text, interrupt: false);
    }

    /// <summary>E was pressed on a prompt. The game acts on it; this only says when you cannot pay.</summary>
    public static void PressedOnPrompt()
    {
        _spentUntil = Time.unscaledTime + 1.5f;
        var cost = BeneathText.Cost(RawPrompt(), Beneath.GoldColourHex);
        if (cost > Beneath.Gold) SayTooDear();
    }

    /// <summary>The mod is about to buy something itself (PickupAssist): report the gold it takes.</summary>
    public static void Buying() => _spentUntil = Time.unscaledTime + 1.5f;

    public static void SayTooDear() => Speech.Say(string.Format(Strings.BnTooDear, Beneath.Gold));

    private static void Gold(float now)
    {
        var gold = Beneath.Gold;
        if (_gold >= 0 && gold < _gold && now < _spentUntil)
        {
            Log.Info("Beneath", $"spent {_gold - gold} gold, {gold} left");
            Speech.Say(string.Format(Strings.BnSpent, _gold - gold, gold), interrupt: false);
        }
        _gold = gold;
    }

    /// <summary>Standing at a station that shows its prompt only when faced: turn to it.</summary>
    public static bool FaceStation()
    {
        var t = StationInside();
        var p = Game.Player;
        if (t == null || p == null) return false;
        var to = t.position - p.transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.01f) return false;
        Log.Info("Beneath", $"turn to station '{t.name}'");
        p.SetRotation(Quaternion.Euler(0f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0f));
        return true;
    }

    private static Transform StationInside()
    {
        foreach (var x in UnityEngine.Object.FindObjectsOfType<BeneathEnchantStation>()) if (x != null && x.playerIsInside) return x.transform;
        foreach (var x in UnityEngine.Object.FindObjectsOfType<BeneathGuidingLightStation>()) if (x != null && x.playerIsInside) return x.transform;
        foreach (var x in UnityEngine.Object.FindObjectsOfType<BeneathPursuerSummonStation>()) if (x != null && x.playerIsInside) return x.transform;
        return null;
    }

    // ---- hub --------------------------------------------------------------------------------------

    private static void ClassInfo()
    {
        ClassSelectZone on = null;
        if (_stands != null)
            foreach (var z in _stands) if (z != null && z.playerIsInside) { on = z; break; }
        if (on == _on) return;
        _on = on;
        if (on == null) return;
        var c = BeneathSpots.ClassOf(on);
        var ui = on.classInfoUI;
        if (c == null || ui == null) return;
        var powers = new[] { UiText.Of(ui.power1TMP), UiText.Of(ui.power2TMP), UiText.Of(ui.power3TMP) }
            .Select(TextClean.Clean).Where(s => s.Length > 0);
        Speech.Say(string.Format(Strings.BnClassInfo, c.name, Percent(c.healthMultiplier), Percent(c.damageMultiplier),
            Percent(c.speedMultiplier), Percent(c.weaponHealthMultiplier)), interrupt: false);
        var ability = TextClean.Clean(UiText.Of(ui.abilityTMP));
        if (ability.Length > 0) Speech.Say(string.Format(Strings.BnAbility, ability), interrupt: false);
        var list = string.Join(", ", powers);
        if (list.Length > 0) Speech.Say(string.Format(Strings.BnPowers, list), interrupt: false);
    }

    private static int Percent(float f) => Mathf.RoundToInt(f * 100f);

    /// <summary>
    /// The upgrade shop opens with nothing selected when no controller is in use, and then the arrow
    /// keys have nothing to move from. MenuReader reads the buttons.
    /// </summary>
    private static void UpgradeShop()
    {
        if (!PersistentUpgradeUI.Show) { _shop = false; return; }
        var sel = EventSystem.current?.currentSelectedGameObject;
        var good = sel != null && sel.GetComponentInParent<PersistentUpgradeUI>() != null && UiText.Visible(sel.transform);
        if (!_shop)
        {
            PersistentUpgradeUI ui = null;
            foreach (var x in UnityEngine.Object.FindObjectsOfType<PersistentUpgradeUI>()) if (x != null && x.showing) ui = x;
            if (ui == null) return; // it opens on the next frame
            _shop = true;
            Speech.Say(Strings.BnUpgrades + ", " + (ui.isFacilityShop
                ? Shards(Beneath.Shards) : string.Format(Strings.BnEnergy, Beneath.Energy)));
        }
        if (good || EventSystem.current == null) return;
        foreach (var b in UnityEngine.Object.FindObjectsOfType<PersistentUpgradeButton>())
        {
            if (b == null || !UiText.Visible(b.transform)) continue;
            var s = b.GetComponentInChildren<Selectable>();
            if (s == null || !s.IsInteractable()) continue;
            Log.Info("Beneath", $"upgrade shop: select '{s.gameObject.name}'");
            EventSystem.current.SetSelectedGameObject(s.gameObject);
            return;
        }
    }

    // ---- in a level ----------------------------------------------------------------------------------

    private static void ExitOpens(float now)
    {
        if (_exits == null) return;
        foreach (var x in _exits)
        {
            if (x == null) continue;
            if (!x.showing) { if (!_closedSince.ContainsKey(x.Pointer)) _closedSince[x.Pointer] = now; continue; }
            if (!_closedSince.TryGetValue(x.Pointer, out var since)) continue;
            _closedSince.Remove(x.Pointer);
            // Exits that open as the level starts are no news.
            if (now - since < 5f) continue;
            Log.Info("Beneath", $"exit open at {x.transform.position}");
            Speech.Say(Strings.BnExitOpen, interrupt: false);
        }
    }

    private static void PursuerComes()
    {
        if (!GameManager.IsBeneath || (!Beneath.PursuerActive && Beneath.CurrentArea != 5)) { _pursuerNear = false; return; }
        var best = float.MaxValue;
        Vector3 at = default;
        var from = Game.Player.transform.position;
        foreach (var g in BeneathSpots.Pursuers())
        {
            var d = (g.transform.position - from).magnitude;
            if (d < best) { best = d; at = g.transform.position; }
        }
        if (best > PursuerFar) { _pursuerNear = false; return; }
        if (_pursuerNear || best > PursuerNear || !Game.Frame(at, out var r, out var f, out _)) return;
        _pursuerNear = true;
        Log.Info("Beneath", $"pursuer at {best:0.0} m");
        Speech.Say($"{Strings.BnPursuer}, {Spatial.Direction(r, f)}, {Spatial.Distance(best)}");
    }

    private static void BossHealth()
    {
        var hud = BossHealthHUD.Instance;
        if (!Beneath.InBossFight || hud == null || (hud.boss == null && hud.islBoss == null)) { _boss.Reset(); return; }
        var mark = _boss.Next(hud.currentBossHealth);
        if (mark > 0) Speech.Say(string.Format(Strings.BnBoss, mark), interrupt: false);
    }

    // ---- the I key --------------------------------------------------------------------------------------

    public static void Say()
    {
        if (!BeneathSpots.Here) { Speech.Say(Strings.BnNotHere); return; }
        var parts = new List<string>();
        if (BeneathSpots.Hub)
        {
            parts.Add(Strings.BnHub);
            parts.Add(string.Format(Strings.BnRank, TextClean.Clean(Beneath.GetRankName(Beneath.Rank))));
            parts.Add(Shards(Beneath.Shards));
            Speech.Say(string.Join(", ", parts));
            return;
        }

        // LevelName's own numbering is roman numerals, which voices read as letters.
        parts.Add($"{TextClean.Clean(Beneath.LevelName(Beneath.CurrentArea))} {Beneath.CurrentLevel + 1}");
        parts.Add(string.Format(Strings.BnGold, Beneath.Gold));
        parts.Add(string.Format(Strings.BnEnergy, Beneath.Energy));
        parts.Add(Shards(Beneath.Shards));
        if (Exit() is { } exit) parts.Add(exit);
        if (Beneath.PursuerActive) parts.Add(Strings.BnPursuerHere);
        if (Beneath.InBossFight && BossHealthHUD.Instance is { } hud && hud != null)
            parts.Add(string.Format(Strings.BnBoss, Percent(Mathf.Clamp01(hud.currentBossHealth))));
        if (Beneath.InChallenge && ChallengeEnemies() is var n && n > 0) parts.Add(string.Format(Strings.EnemiesLeft, n));
        var line = string.Join(", ", parts);
        Log.Info("Beneath", $"status: {line} (exit {Beneath.ExitOpenProgress:0.00}, pursuer {Beneath.PursuerProgress:0})");
        Speech.Say(line);
    }

    /// <summary>
    /// The exit opens by itself after about five minutes (BeneathLevel.Update adds deltaTime / 300)
    /// or for gold at its door. Boss levels and the islands, trickster and last area work differently.
    /// </summary>
    private static string Exit()
    {
        var exits = UnityEngine.Object.FindObjectsOfType<BeneathLevelExit>();
        foreach (var x in exits) if (x != null && x.showing) return Strings.BnExitOpen;
        if (Beneath.InTransition || Beneath.CurrentArea > 2 || Beneath.CurrentLevelHasBossRoom()) return null;
        var left = (1f - Beneath.ExitOpenProgress) * 300f;
        if (left <= 0f) return null;
        return string.Format(Strings.BnExitIn, BeneathText.Duration(left), Beneath.GetExitOpenCost());
    }

    private static int ChallengeEnemies()
    {
        foreach (var room in UnityEngine.Object.FindObjectsOfType<ChallengeRoom>())
        {
            if (room == null || !room.isActive || room.enemies == null) continue;
            var n = 0;
            for (var i = 0; i < room.enemies.Count; i++)
                if (room.enemies[i] is { } e && e != null && !e.IsDead()) n++;
            return n;
        }
        return 0;
    }

    private static string Shards(int n) => n == 1 ? Strings.BnShard : string.Format(Strings.BnShards, n);
}
