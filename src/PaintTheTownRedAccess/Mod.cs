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

        try { FocusGuard.Tick(); }
        catch (Exception ex) { Log.Once("FocusGuard", ex); }

        try { ButtonMenu.Tick(); }
        catch (Exception ex) { Log.Once("ButtonMenu", ex); }

        try { WorkshopMenu.Tick(); }
        catch (Exception ex) { Log.Once("WorkshopMenu", ex); }

        try { Hotkeys.Tick(); }
        catch (Exception ex) { Log.Once("Hotkeys", ex); }

        try { RewiredDump.Tick(); }
        catch (Exception ex) { Log.Once("RewiredDump", ex); }

        try { MenuReader.Tick(); }
        catch (Exception ex) { Log.Once("MenuReader", ex); }

        try { ScreenWatch.Tick(); }
        catch (Exception ex) { Log.Once("ScreenWatch", ex); }

        try { BeneathWatch.Tick(); }
        catch (Exception ex) { Log.Once("BeneathWatch", ex); }

        try { Cutscenes.Tick(); }
        catch (Exception ex) { Log.Once("Cutscenes", ex); }

        try { EnemyRadar.Tick(); }
        catch (Exception ex) { Log.Once("EnemyRadar", ex); }

        try { FightCues.Tick(); }
        catch (Exception ex) { Log.Once("FightCues", ex); }

        try { Turning.Tick(); }
        catch (Exception ex) { Log.Once("Turning", ex); }

        try { KeyRemap.Tick(); }
        catch (Exception ex) { Log.Once("KeyRemap", ex); }

        try { DangerProbe.Tick(); }
        catch (Exception ex) { Log.Once("DangerProbe", ex); }
        try { WaterGuard.Tick(); }
        catch (Exception ex) { Log.Once("WaterGuard", ex); }
        try { Places.Tick(); }
        catch (Exception ex) { Log.Once("Places", ex); }
        try { BrawlersBlunder.Tick(); }
        catch (Exception ex) { Log.Once("BrawlersBlunder", ex); }
        try { WallBump.Tick(); }
        catch (Exception ex) { Log.Once("WallBump", ex); }
        try { PathSounds.Tick(); }
        catch (Exception ex) { Log.Once("PathSounds", ex); }
        try { Openings.Tick(); }
        catch (Exception ex) { Log.Once("Openings", ex); }
        try { Compass.Tick(); }
        catch (Exception ex) { Log.Once("Compass", ex); }
        try { AutoWalk.Tick(); }
        catch (Exception ex) { Log.Once("AutoWalk", ex); }
        try { WeaponSeek.Tick(); }
        catch (Exception ex) { Log.Once("WeaponSeek", ex); }
        try { TrapWarning.Tick(); }
        catch (Exception ex) { Log.Once("TrapWarning", ex); }

        try { WeaponReach.Tick(); }
        catch (Exception ex) { Log.Once("WeaponReach", ex); }
        try { HitCheck.Tick(); }
        catch (Exception ex) { Log.Once("HitCheck", ex); }

        try { PickupAssist.Tick(); }
        catch (Exception ex) { Log.Once("PickupAssist", ex); }

        try { Scanner.Tick(); }
        catch (Exception ex) { Log.Once("Scanner", ex); }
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
        Reset("ButtonMenu", ButtonMenu.OnSceneLoaded);
        Reset("WorkshopMenu", WorkshopMenu.OnSceneLoaded);
        Reset("LevelButtons", LevelButtons.OnSceneLoaded);
    }

    private static void Reset(string module, Action reset)
    {
        try { reset(); }
        catch (Exception ex) { Log.Warn("Scene", $"{module} reset failed: {ex.Message}"); Log.Once("Scene." + module, ex); }
    }

    public override void OnDeinitializeMelon() => Speech.Shutdown();
}
