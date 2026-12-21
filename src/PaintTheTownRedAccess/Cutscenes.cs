using Il2Cpp;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PaintTheTownRedAccess;

/// <summary>
/// Audio description for the story scenes. The game has no video files: every scene plays in the
/// engine, so each one is followed by its own state (all read from decompiled code, see FINDINGS):
///   - the lift ride into the Beneath facility, with the captions the game types on screen
///   - the four boss entrances, what changes during The End's fight, and the four boss deaths
///   - the island altar, the fire door, the captive, the iron maiden
///   - the ending and the credits scene
/// Lines are queued behind other speech and timed on the game's clock, so a pause holds them.
/// Settings.SceneDescriptions turns it off. Logs "[Cutscene]".
/// </summary>
internal static class Cutscenes
{
    private const float LiftTravel = 150f; // IntroElevator.startOffset, metres
    private const float CaptionStill = 0.5f;

    private static readonly Narration _n = new();
    private static readonly Dictionary<IntPtr, TypedCaption> _captions = new();
    private static readonly HashSet<string> _told = new();

    private static string _scene = "";
    private static float _loaded, _nextTick, _nextFind;

    private static CreditsScene _credits;
    private static IntroElevator _lift;
    private static bool _liftRide;
    private static float _liftEnd;

    private static NecromancerBossSetup _necro;
    private static TRIBossSetup _trick;
    private static IslandAltar[] _altars;
    private static BossDoorTrigger[] _doors;
    private static IronMaiden[] _maidens;
    private static CaptiveRoom[] _captives;
    private static Rise _intro, _fight, _altar, _maiden, _captive, _necroDead, _trickDying, _trickDead, _islDead,
        _endDead, _wayGone, _throneGone, _lords, _lordsGone, _katana;
    private static bool _islAlive, _trickFought;
    private static float _altarAt;
    private static int _doorState;

    public static void OnSceneLoaded()
    {
        _scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        _loaded = Time.time;
        _nextTick = _nextFind = 0f;
        _n.Stop();
        _captions.Clear();
        _told.Clear();
        _credits = null;
        _lift = null;
        _liftRide = false;
        _liftEnd = 0f;
        _necro = null;
        _trick = null;
        _altars = null;
        _doors = null;
        _maidens = null;
        _captives = null;
        _intro = _fight = _altar = _maiden = _captive = _necroDead = _trickDying = _trickDead = _islDead = default;
        _endDead = _wayGone = _throneGone = _lords = _lordsGone = _katana = default;
        _islAlive = _trickFought = false;
        _altarAt = 0f;
        _doorState = 0;
    }

    public static void Tick()
    {
        if (!Settings.SceneDescriptions) return;
        var now = Time.time;
        while (_n.Next(now) is { } line) Say(line);
        // Time.time stands still in a pause, so this runs on the real clock.
        if (Time.unscaledTime < _nextTick) return;
        _nextTick = Time.unscaledTime + 0.1f;

        if (_scene == "BeneathHub") Lift(now);
        else if (_scene == "CoveCreditsScene") Credits(now);
        else if (GameManager.IsBeneath) InBeneath(now);
    }

    private static void Say(string line)
    {
        Log.Info("Cutscene", line);
        Speech.Say(line, interrupt: false);
    }

    private static void Play(string name, float now, params (float, string)[] lines)
    {
        Log.Info("Cutscene", $"scene: {name}");
        _n.Start(now, lines);
    }

    /// <summary>True the first time in this level.</summary>
    private static bool Once(string key) => _told.Add(key);

    // ---- the lift into the facility --------------------------------------------------------------------

    private static void Lift(float now)
    {
        if (_lift == null)
        {
            if (Time.unscaledTime < _nextFind) return;
            _nextFind = Time.unscaledTime + (now - _loaded < 5f ? 0.3f : 10f);
            _lift = UnityEngine.Object.FindObjectOfType<IntroElevator>();
            if (_lift == null) return;
        }

        // Skipped (the usual case once it has been seen): Start sets the ride to finished at once.
        if (!_liftRide && _liftEnd == 0f && _lift.time > 0f && _lift.time < 1f && !_lift.skipIntro)
        {
            _liftRide = true;
            Play("lift", now, (0.5f, Strings.CsLift), (14.5f, Strings.CsLiftArches));
        }
        if (_liftRide)
        {
            if ((1f - _lift.time) * LiftTravel < 24f && Once("hall")) _n.Start(now, (0f, Strings.CsLiftHall));
            if (_lift.time >= 1f)
            {
                _liftRide = false;
                _liftEnd = now;
                _n.Start(now, (0.3f, Strings.CsLiftStops));
            }
        }

        // The captions belong to the ride. The rank lines also come up on every later visit, where I says the rank.
        if (_liftRide || (_liftEnd > 0f && now - _liftEnd < 20f))
        {
            Captions(_lift.introTexts, now);
            Captions(_lift.rankings, now);
        }

        // The warning when something is carried back into the facility that should not be there.
        var texts = _lift.introTexts;
        if (texts == null || texts.Length == 0 || texts[0] == null) return;
        var warning = texts[0].transform.parent?.Find("AnomalousMaterialsDetected");
        if (warning == null || !UiText.Visible(warning)) { _told.Remove("warning"); return; }
        if (Once("warning"))
            Say(string.Join(" ", warning.GetComponentsInChildren<TMP_Text>().Where(UiText.Showing).Select(t => TextClean.Clean(t.text))));
    }

    private static void Captions(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<GameObject> holders, float now)
    {
        if (holders == null) return;
        foreach (var g in holders)
        {
            if (g == null || !g.activeInHierarchy) continue;
            foreach (var t in g.GetComponentsInChildren<TMP_Text>())
            {
                if (t == null) continue;
                if (!_captions.TryGetValue(t.Pointer, out var c)) _captions[t.Pointer] = c = new TypedCaption(CaptionStill);
                if (c.Next(UiText.Showing(t) ? TextClean.Clean(t.text) : "", now) is { } line) Say(line);
            }
        }
    }

    // ---- in the Beneath ------------------------------------------------------------------------------------

    private static void InBeneath(float now)
    {
        if (ModuleLevelGenerator.GeneratingLevel) return;
        if (Time.unscaledTime >= _nextFind)
        {
            _nextFind = Time.unscaledTime + 3f;
            _altars = UnityEngine.Object.FindObjectsOfType<IslandAltar>();
            _doors = UnityEngine.Object.FindObjectsOfType<BossDoorTrigger>();
            _maidens = UnityEngine.Object.FindObjectsOfType<IronMaiden>();
            _captives = UnityEngine.Object.FindObjectsOfType<CaptiveRoom>();
        }
        BossEntrance(now);
        BossScenes(now);
        Altar(now);
        Door(now);

        var shut = false;
        if (_maidens != null) foreach (var m in _maidens) if (m != null && m.playerIsInside) shut = true;
        if (_maiden.Up(shut)) Play("iron maiden", now, (0f, Strings.CsMaiden));

        var saved = false;
        if (_captives != null) foreach (var c in _captives) if (c != null && c.captiveSaved) saved = true;
        if (_captive.Up(saved)) Play("captive", now, (0.3f, Strings.CsCaptive));
    }

    private static void BossEntrance(float now)
    {
        if (_intro.Up(Beneath.InBossFightIntro))
        {
            if (FIRBossSetup.Instance != null && Once("end"))
                Play("The End enters", now, (0.5f, Strings.CsEnd), (6f, Strings.CsEndBeam));
            else if (ISLBossSetup.Instance != null)
                Play("Aberration enters", now, (0.3f, Strings.CsIsland), (4f, Strings.CsIslandRoom));
            else if ((_necro = UnityEngine.Object.FindObjectOfType<NecromancerBossSetup>()) != null)
                Play("Necromancer enters", now, (0.3f, Strings.CsNecro), (3f, Strings.CsNecroRoom));
            else if ((_trick = UnityEngine.Object.FindObjectOfType<TRIBossSetup>()) != null)
                Play("Trickster enters", now, (3f, Strings.CsTrickster));
        }
        if (_fight.Up(Beneath.InBossFight) && _necro != null)
            Play("Necromancer fight", now, (0f, Strings.CsNecroFight));
    }

    private static void BossScenes(float now)
    {
        // Each death runs into a fade to black, then the next level loads.
        if (_necro != null && _necroDead.Up(_necro.bossEnemy != null && _necro.bossEnemy.IsDead()))
            Play("Necromancer dies", now, (0.5f, Strings.CsNecroDead), (6f, Strings.CsFade));

        if (_trick != null)
        {
            if (_trickDying.Up(Beneath.InBossFight && Beneath.BossStopMusic)) Play("Trickster dies", now, (0f, Strings.CsTricksterSpin));
            // The flag goes on with the fight and off when the last explosion ends it.
            if (_trick.fightHappening) _trickFought = true;
            if (_trickDead.Up(_trickFought && !_trick.fightHappening))
                Play("Trickster gone", now, (0f, Strings.CsTricksterDead), (4f, Strings.CsFade));
        }

        var isl = ISLBossSetup.Instance;
        if (isl != null && isl.fightRunning)
        {
            var hud = BossHealthHUD.Instance;
            var health = hud != null ? hud.currentBossHealth : 0f;
            // The bar starts out empty for a moment.
            if (health > 0.5f) _islAlive = true;
            if (_islDead.Up(_islAlive && (Beneath.BossKilledThisLevel || health <= 0f)))
                Play("Aberration dies", now, (0f, Strings.CsIslandDead), (6f, Strings.CsFade));
        }

        var end = FIRBossSetup.Instance;
        if (end == null) return;
        if (_endDead.Up(end.bossDead))
        {
            // FlyAway: 5 s to the beam while the view turns down, white from 5 s, black from 18 s.
            Play("the ending", now, (0.5f, Strings.CsEnding), (6.5f, Strings.CsEndingRise), (18.5f, Strings.CsEndingBlack));
            return;
        }
        if (end.bossDead) return;
        if (_katana.Up(end.laserKatana != null && end.laserKatana.activeSelf))
            Play("laser katana", now, (0f, Strings.CsKatana));
        // StartFight drops what is left of the way in, has The End stand up, then takes the first throne away
        // and brings on the glowing cracks and the blood rain.
        if (_wayGone.Up(_told.Contains("end") && end.pathObjects != null && end.pathProgress >= end.pathObjects.Length)) Say(Strings.CsEndWay);
        if (_throneGone.Up(_told.Contains("end") && end.bossThroneFirst != null && !end.bossThroneFirst.activeSelf))
            Play("The End fights", now, (0f, Strings.CsEndFight));
        if (_lords.Up(end.fightingLords)) { Once("lords"); Play("pillars rise", now, (0f, Strings.CsPillars)); }
        if (_lordsGone.Up(_told.Contains("lords") && !end.fightingLords))
            Play("pillars sink", now, (0f, Strings.CsPillarsGone));
    }

    private static void Altar(float now)
    {
        IslandAltar on = null;
        if (_altars != null) foreach (var a in _altars) if (a != null && a.playerIsInside) on = a;
        if (_altar.Up(on != null))
        {
            _altarAt = now;
            Play("altar", now, (0.3f, Strings.CsAltar), (10f, Strings.CsAltarJoin), (14f, Strings.CsFade));
        }
        if (on == null || now - _altarAt < 3f || _told.Contains("joined")) return;
        if (!Near(on.artifactIdle, on.artifactCombined1) || !Near(on.artifactPlayer, on.artifactCombined2)) return;
        Once("joined");
        if (now - _altarAt < 10f) _n.Start(now, (0f, Strings.CsAltarJoin), (3.6f, Strings.CsFade));
    }

    private static bool Near(Transform a, Transform b) =>
        a != null && b != null && (a.position - b.position).sqrMagnitude < 0.0004f;

    /// <summary>State: 0 turn to the door, 1 to 3 its symbols light up in turn, 4 it opens, 5 done.</summary>
    private static void Door(float now)
    {
        if (_doors == null) return;
        foreach (var d in _doors)
        {
            if (d == null || !d.startedSequence) continue;
            var state = (int)d.state;
            if (Once("door")) { _doorState = state; Play("fire door", now, (0.2f, Strings.CsDoor)); }
            if (state == _doorState) return;
            _doorState = state;
            if (state == 1) _n.Start(now, (0.2f, Strings.CsDoorSymbol));
            else if (state == 3) _n.Start(now, (0f, Strings.CsDoorGlow));
            else if (state == 4) _n.Start(now, (0f, Strings.CsDoorOpen));
            return;
        }
    }

    // ---- the credits scene ---------------------------------------------------------------------------------

    private static void Credits(float now)
    {
        if (now - _loaded < 0.5f) return;
        if (_credits == null)
        {
            if (Time.unscaledTime < _nextFind) return;
            _nextFind = Time.unscaledTime + 1f;
            _credits = UnityEngine.Object.FindObjectOfType<CreditsScene>();
            if (_credits == null) return;
        }
        if (!Once("credits")) return;
        // Only straight after winning does anything happen here; from the menu it is a still view.
        var won = _credits.flyingDude != null && _credits.flyingDude.activeSelf;
        // Beam fades from 4 s to 14 s; at 20 s a body appears 30 m up and falls.
        if (won)
            Play("credits after winning", now, (0f, Strings.CsCreditsWon), (8f, Strings.CsBeamFades), (13.5f, Strings.CsBeamGone),
                (21f, Strings.CsBodyFalls), (26f, CreditsText()));
        else Play("credits", now, (0f, Strings.CsCredits), (4f, CreditsText()));
    }

    private static string CreditsText()
    {
        var lines = new List<string>();
        foreach (var c in UnityEngine.Object.FindObjectsOfType<Canvas>())
        {
            if (c == null || !c.isRootCanvas) continue;
            foreach (var t in c.GetComponentsInChildren<Transform>())
            {
                // The back button is the menu reader's.
                if (t == null || t.GetComponentInParent<Selectable>() != null || !UiText.Visible(t)) continue;
                var text = TextClean.Clean(UiText.Own(t));
                if (text.Length > 2 && !lines.Contains(text)) lines.Add(text);
            }
        }
        return string.Join(". ", lines);
    }
}
