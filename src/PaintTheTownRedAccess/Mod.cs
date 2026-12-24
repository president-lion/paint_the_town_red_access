using MelonLoader;
using MelonLoader.Utils;

[assembly: MelonInfo(typeof(PaintTheTownRedAccess.Mod), "Paint the Town Red Access", "0.1.0", "president-lion")]
[assembly: MelonGame("South East Games", "Paint The Town Red")]

namespace PaintTheTownRedAccess;

/// <summary>Entry point: starts speech and runs the per-frame tick.</summary>
public sealed class Mod : MelonMod
{
    private float _nextHeartbeat;

    public override void OnInitializeMelon()
    {
        Log.Init(LoggerInstance);
        Settings.Init();
        FreezeWatch.Start(Log.Dir);
        Speech.Preload(MelonEnvironment.UserLibsDirectory);
        Speech.Init(Settings.Backend);
        Speech.Say(Strings.Loaded);
    }

    public override void OnLateInitializeMelon()
    {
        if (Settings.RunInBackground) UnityEngine.Application.runInBackground = true;
    }

    public override void OnUpdate()
    {
        if (Settings.DebugLog && UnityEngine.Time.unscaledTime >= _nextHeartbeat)
        {
            _nextHeartbeat = UnityEngine.Time.unscaledTime + 3f;
            try { Heartbeat(); } catch (Exception ex) { Log.Once("Heartbeat", ex); }
        }

        try { Watched(); }
        catch (Exception ex) { Log.Once("FreezeWatch", ex); }

        try { FreezeWatch.At("FocusGuard"); FocusGuard.Tick(); }
        catch (Exception ex) { Log.Once("FocusGuard", ex); }

        try { FreezeWatch.At("ButtonMenu"); ButtonMenu.Tick(); }
        catch (Exception ex) { Log.Once("ButtonMenu", ex); }

        try { FreezeWatch.At("WorkshopMenu"); WorkshopMenu.Tick(); }
        catch (Exception ex) { Log.Once("WorkshopMenu", ex); }

        try { FreezeWatch.At("Hotkeys"); Hotkeys.Tick(); }
        catch (Exception ex) { Log.Once("Hotkeys", ex); }

        try { FreezeWatch.At("RewiredDump"); RewiredDump.Tick(); }
        catch (Exception ex) { Log.Once("RewiredDump", ex); }

        try { FreezeWatch.At("MenuReader"); MenuReader.Tick(); }
        catch (Exception ex) { Log.Once("MenuReader", ex); }

        try { FreezeWatch.At("ScreenWatch"); ScreenWatch.Tick(); }
        catch (Exception ex) { Log.Once("ScreenWatch", ex); }

        try { FreezeWatch.At("BeneathWatch"); BeneathWatch.Tick(); }
        catch (Exception ex) { Log.Once("BeneathWatch", ex); }

        try { FreezeWatch.At("Cutscenes"); Cutscenes.Tick(); }
        catch (Exception ex) { Log.Once("Cutscenes", ex); }

        try { FreezeWatch.At("EnemyRadar"); EnemyRadar.Tick(); }
        catch (Exception ex) { Log.Once("EnemyRadar", ex); }

        try { FreezeWatch.At("FightCues"); FightCues.Tick(); }
        catch (Exception ex) { Log.Once("FightCues", ex); }

        try { FreezeWatch.At("Turning"); Turning.Tick(); }
        catch (Exception ex) { Log.Once("Turning", ex); }

        try { FreezeWatch.At("KeyRemap"); KeyRemap.Tick(); }
        catch (Exception ex) { Log.Once("KeyRemap", ex); }

        try { FreezeWatch.At("DangerProbe"); DangerProbe.Tick(); }
        catch (Exception ex) { Log.Once("DangerProbe", ex); }
        try { FreezeWatch.At("WaterGuard"); WaterGuard.Tick(); }
        catch (Exception ex) { Log.Once("WaterGuard", ex); }
        try { FreezeWatch.At("Places"); Places.Tick(); }
        catch (Exception ex) { Log.Once("Places", ex); }
        try { FreezeWatch.At("BrawlersBlunder"); BrawlersBlunder.Tick(); }
        catch (Exception ex) { Log.Once("BrawlersBlunder", ex); }

        try { FreezeWatch.At("ArenaModes"); ArenaModes.Tick(); ArenaModes.KeepHostile(); }
        catch (Exception ex) { Log.Once("ArenaModes", ex); }

        try { FreezeWatch.At("Duel"); Duel.Tick(); }
        catch (Exception ex) { Log.Once("Duel", ex); }
        try { FreezeWatch.At("WallBump"); WallBump.Tick(); }
        catch (Exception ex) { Log.Once("WallBump", ex); }
        try { FreezeWatch.At("PathSounds"); PathSounds.Tick(); }
        catch (Exception ex) { Log.Once("PathSounds", ex); }
        try { FreezeWatch.At("Openings"); Openings.Tick(); }
        catch (Exception ex) { Log.Once("Openings", ex); }
        try { FreezeWatch.At("Compass"); Compass.Tick(); }
        catch (Exception ex) { Log.Once("Compass", ex); }
        try { FreezeWatch.At("AutoWalk"); AutoWalk.Tick(); }
        catch (Exception ex) { Log.Once("AutoWalk", ex); }
        try { FreezeWatch.At("WeaponSeek"); WeaponSeek.Tick(); }
        catch (Exception ex) { Log.Once("WeaponSeek", ex); }
        try { FreezeWatch.At("TrapWarning"); TrapWarning.Tick(); }
        catch (Exception ex) { Log.Once("TrapWarning", ex); }

        try { FreezeWatch.At("WeaponReach"); WeaponReach.Tick(); }
        catch (Exception ex) { Log.Once("WeaponReach", ex); }
        try { FreezeWatch.At("HitCheck"); HitCheck.Tick(); }
        catch (Exception ex) { Log.Once("HitCheck", ex); }

        try { FreezeWatch.At("PickupAssist"); PickupAssist.Tick(); }
        catch (Exception ex) { Log.Once("PickupAssist", ex); }

        try { FreezeWatch.At("Scanner"); Scanner.Tick(); }
        catch (Exception ex) { Log.Once("Scanner", ex); }

        FreezeWatch.At("game");
    }

    /// <summary>Tells FreezeWatch a frame began, and which key was pressed last.</summary>
    private static void Watched()
    {
        FreezeWatch.Frame(Game.InPlay && UnityEngine.Application.isFocused);
        if (!UnityEngine.Input.anyKeyDown) return;
        for (var k = UnityEngine.KeyCode.Backspace; k <= UnityEngine.KeyCode.Mouse6; k++)
            if (UnityEngine.Input.GetKeyDown(k)) { FreezeWatch.Key(k.ToString()); return; }
    }

    /// <summary>Diagnostic: proves the tick runs and shows the scene and UI selection.</summary>
    private static void Heartbeat()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var sel = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
        Log.Info("Beat", $"t={UnityEngine.Time.unscaledTime:0} scene={scene} selected={(sel != null ? UiDump.PathOf(sel.transform) : "<none>")}");
    }

    public override void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
        Log.Info("Scene", $"loaded {buildIndex} {sceneName}");
        // Each reset on its own, so one failing module cannot leave the others stale for the new scene.
        Reset("MenuReader", MenuReader.OnSceneLoaded);
        Reset("ScreenWatch", ScreenWatch.OnSceneLoaded);
        Reset("EnemyRadar", EnemyRadar.OnSceneLoaded);
        Reset("FightCues", FightCues.OnSceneLoaded);
        Reset("Scanner", Scanner.OnSceneLoaded);
        Reset("BeneathWatch", BeneathWatch.OnSceneLoaded);
        Reset("Cutscenes", Cutscenes.OnSceneLoaded);
        Reset("BeneathSpots", BeneathSpots.OnSceneLoaded);
        Reset("DangerProbe", DangerProbe.OnSceneLoaded);
        Reset("WaterGuard", WaterGuard.OnSceneLoaded);
        Reset("Places", Places.OnSceneLoaded);
        Reset("TrapWarning", TrapWarning.OnSceneLoaded);
        Reset("WeaponSeek", WeaponSeek.OnSceneLoaded);
        Reset("PathGuide", PathGuide.OnSceneLoaded);
        Reset("AutoWalk", AutoWalk.OnSceneLoaded);
        Reset("PathSounds", PathSounds.OnSceneLoaded);
        Reset("WeaponReach", WeaponReach.OnSceneLoaded);
        Reset("Openings", Openings.OnSceneLoaded);
        Reset("WallBump", WallBump.OnSceneLoaded);
        Reset("BrawlersBlunder", BrawlersBlunder.OnSceneLoaded);
        Reset("ArenaModes", ArenaModes.OnSceneLoaded);
        Reset("Duel", Duel.OnSceneLoaded);
        Reset("HitCalls", HitCalls.OnSceneLoaded);
        Reset("ButtonMenu", ButtonMenu.OnSceneLoaded);
        Reset("WorkshopMenu", WorkshopMenu.OnSceneLoaded);
        Reset("LevelButtons", LevelButtons.OnSceneLoaded);
    }

    private static void Reset(string module, Action reset)
    {
        try { reset(); }
        catch (Exception ex) { Log.Warn("Scene", $"{module} reset failed: {ex.Message}"); Log.Once("Scene." + module, ex); }
    }

    public override void OnDeinitializeMelon()
    {
        FreezeWatch.Stop();
        Speech.Shutdown();
    }
}
