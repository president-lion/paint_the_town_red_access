using MelonLoader;

namespace PaintTheTownRedAccess;

/// <summary>User settings, stored by MelonLoader in UserData\MelonPreferences.cfg.</summary>
internal static class Settings
{
    private static MelonPreferences_Entry<string> _backend;
    private static MelonPreferences_Entry<bool> _debugLog;
    private static MelonPreferences_Entry<bool> _runInBackground;
    private static MelonPreferences_Entry<bool> _radar;
    private static MelonPreferences_Entry<float> _radarRange;
    private static MelonPreferences_Entry<bool> _arrowTurning;
    private static MelonPreferences_Entry<float> _turnSpeed;
    private static MelonPreferences_Entry<float> _cueVolume;

    public static string Backend => _backend?.Value ?? "auto";
    public static bool DebugLog => _debugLog?.Value ?? false;
    public static bool RunInBackground => _runInBackground?.Value ?? false;
    public static float RadarRange => Math.Clamp(_radarRange?.Value ?? 20f, 3f, 100f);
    public static bool ArrowTurning => _arrowTurning?.Value ?? true;
    public static float TurnSpeed => Math.Clamp(_turnSpeed?.Value ?? 1f, 0.1f, 5f);
    // Above 1 amplifies (FMOD channel volume). Replaces the old 0-1 CueVolume entry.
    public static float CueVolume => Math.Clamp(_cueVolume?.Value ?? 2f, 0f, 4f);
    public static bool PickupAssist => _pickupAssist?.Value ?? true;
    /// <summary>Metres added to the measured reach of what you hold (WeaponReach).</summary>
    public static float ReachOffset => Math.Clamp(_reach?.Value ?? 0f, -2f, 2f);
    public static bool HitBeep => _hitBeep?.Value ?? true;
    public static bool DangerWarning => _danger?.Value ?? true;
    public static bool KeyRemap => _keyRemap?.Value ?? true;
    private static MelonPreferences_Entry<bool> _danger, _keyRemap;
    private static MelonPreferences_Entry<bool> _hitBeep;
    private static MelonPreferences_Entry<float> _reach;
    private static MelonPreferences_Entry<bool> _pickupAssist;

    public static bool Radar
    {
        get => _radar?.Value ?? true;
        set { if (_radar != null) { _radar.Value = value; MelonLoader.MelonPreferences.Save(); } }
    }

    /// <summary>Sounds for blocked and open ways and doors around you (PathSounds, N).</summary>
    public static bool PathSounds
    {
        get => _pathSounds?.Value ?? true;
        set { if (_pathSounds != null) { _pathSounds.Value = value; MelonPreferences.Save(); } }
    }
    private static MelonPreferences_Entry<bool> _pathSounds;

    /// <summary>A tick at each compass point while an arrow key turns you (Compass).</summary>
    public static bool CompassTicks => _compassTicks?.Value ?? true;
    private static MelonPreferences_Entry<bool> _compassTicks;

    /// <summary>Say the name of a room or area when you walk into it (Places).</summary>
    public static bool PlaceNames => _placeNames?.Value ?? true;
    /// <summary>Your feet stop at the edge of deadly water (WaterGuard).</summary>
    public static bool WaterStop => _waterStop?.Value ?? false;
    /// <summary>Say where your hits land, "smashed their head" (HitCalls).</summary>
    public static bool HitCalls => _hitCalls?.Value ?? true;
    private static MelonPreferences_Entry<bool> _hitCalls;
    /// <summary>Say what the picture shows in the story scenes (Cutscenes).</summary>
    public static bool SceneDescriptions => _scenes?.Value ?? true;
    /// <summary>Kills, falls, someone behind you, hurts, blocks, low health (FightCues).</summary>
    public static bool FightSounds => _fight?.Value ?? true;
    private static MelonPreferences_Entry<bool> _placeNames, _waterStop, _scenes, _fight;

    public static void Init()
    {
        var cat = MelonPreferences.CreateCategory("PaintTheTownRedAccess", "Paint the Town Red Access");
        _backend = cat.CreateEntry("Backend", "auto", "Speech backend",
            "Prism backend name (nvda, jaws, sapi, onecore, ...) or auto");
        _radar = cat.CreateEntry("EnemySounds", true, "Enemy sounds",
            "A positional sound for each nearby hostile enemy, and a warning when one attacks you");
        _radarRange = cat.CreateEntry("EnemySoundRange", 20f, "Enemy sound range",
            "How far away, in metres, enemies are heard");
        _arrowTurning = cat.CreateEntry("ArrowTurning", true, "Arrow keys turn",
            "Left and right arrows turn instead of strafing (A and D still strafe)");
        _turnSpeed = cat.CreateEntry("TurnSpeed", 1f, "Turn speed",
            "Multiplies the game's gamepad turn speed for the arrow keys");
        _cueVolume = cat.CreateEntry("CueLoudness", 2f, "Mod sound loudness", "1 = as recorded, up to 4 to amplify, 0 = silent");
        _danger = cat.CreateEntry("DangerWarning", true, "Water and drop warning",
            "A crackle from the direction of deadly water or a big drop near you");
        _pathSounds = cat.CreateEntry("PathSounds", true, "Path sounds",
            "While you move, a sound when a way ahead, behind, left or right becomes blocked, opens up or has a door");
        _compassTicks = cat.CreateEntry("CompassTicks", true, "Compass ticks",
            "A tick at each of the eight compass points while the arrow keys turn you, high for north and low for south");
        _placeNames = cat.CreateEntry("PlaceNames", true, "Place names",
            "Say the name of a room or area when you walk into it");
        _scenes = cat.CreateEntry("SceneDescriptions", true, "Scene descriptions",
            "Say what can be seen in the story scenes: the lift ride, boss entrances, the ending and the credits");
        _fight = cat.CreateEntry("FightSounds", true, "Fight sounds",
            "Sounds for enemies killed, knocked down, back up or close behind you, for being hurt, blocking, low health, an empty gun and running out of stamina");
        _hitCalls = cat.CreateEntry("HitCalls", true, "Say where your hits land",
            "After each of your hits, what it did and where: smashed their head, sliced off their left arm");
        _waterStop = cat.CreateEntry("WaterStop", true, "Stop at deadly water",
            "Your feet stop at the edge of water that would kill you, and Space does nothing while a jump would land in it");
        _keyRemap = cat.CreateEntry("KeyRemap", true, "Keyboard attack and block",
            "G attacks, Y blocks, X drops (instead of G)");
        _hitBeep = cat.CreateEntry("HitBeep", true, "Swing-would-hit beep",
            "A quiet beep every 100 ms while a swing straight ahead would hit someone");
        _reach = cat.CreateEntry("ReachOffset", 0f, "Hit beep distance adjustment",
            "The hit beep uses the real reach of what you hold. Metres to add: above 0 beeps earlier, below 0 later");
        _pickupAssist = cat.CreateEntry("PickupAssist", true, "Pick up without aiming",
            "If E picks nothing up, take the nearest weapon within reach");
        _debugLog = cat.CreateEntry("DebugLog", true, "Verbose logging");
        _runInBackground = cat.CreateEntry("RunInBackground", false, "Keep running without focus",
            "Development aid: the game normally pauses when its window loses focus");
    }
}
