namespace PaintTheTownRedAccess;

/// <summary>
/// The mod's sound cues. Each is a generated placeholder unless
/// UserData\PaintTheTownRedAccess\sounds\&lt;name&gt;.wav exists, which replaces it
/// (names: enemy, attack, reach, beacon, arrive, edge, danger, hit, break, trap, drop, bump, pathwall, pathopen, pathdoor, compass). Danger and trap are loops.
/// </summary>
internal static class Cues
{
    public enum Cue { Enemy, Attack, Reach, Beacon, Arrive, Edge, Danger, Hit, Break, Trap, Drop, Bump, PathWall, PathOpen, PathDoor, Compass,
                      Kill, Down, GetUp, Behind, Hurt, Blocked, LowHealth, Empty, Tired, AttackHeavy, AttackLethal }

    private static readonly Dictionary<Cue, IntPtr> _sounds = new();
    private static bool _loaded;

    public static string SoundDir => Path.Combine(Log.Dir, "sounds");

    private static bool Loops(Cue cue) => cue is Cue.Danger or Cue.Trap or Cue.LowHealth;

    private static float[] Make(Cue cue) => cue switch
    {
        // A short low knock per nearby enemy.
        Cue.Enemy => WavSynth.Tone(320, 260, 0.07f, WavSynth.Wave.Sine, 9f),
        // An enemy starting an attack on you: a bright rising double blip, distinct from the knock.
        Cue.Attack => WavSynth.Concat(WavSynth.Tone(900, 1300, 0.06f, WavSynth.Wave.Square, 4f),
                                      WavSynth.Silence(0.02f),
                                      WavSynth.Tone(1100, 1600, 0.06f, WavSynth.Wave.Square, 4f)),
        // An attack starting that a block will not stop: a low growl rising into the double blip...
        Cue.AttackHeavy => WavSynth.Concat(WavSynth.Tone(220, 330, 0.12f, WavSynth.Wave.Square, 2f),
                                           WavSynth.Tone(900, 1300, 0.06f, WavSynth.Wave.Square, 4f),
                                           WavSynth.Silence(0.02f),
                                           WavSynth.Tone(1100, 1600, 0.06f, WavSynth.Wave.Square, 4f)),
        // ...and one that would kill you through your block: a fast falling siren, three times. Get out of the way.
        Cue.AttackLethal => WavSynth.Concat(WavSynth.Tone(1800, 700, 0.09f, WavSynth.Wave.Square, 1.5f),
                                            WavSynth.Tone(1800, 700, 0.09f, WavSynth.Wave.Square, 1.5f),
                                            WavSynth.Tone(1800, 700, 0.09f, WavSynth.Wave.Square, 1.5f)),
        // A swing now would hit someone (HitCheck, every 100 ms).
        Cue.Reach => WavSynth.Tone(1500, 1500, 0.04f, WavSynth.Wave.Sine, 6f),
        Cue.Beacon => WavSynth.Tone(1320, 1320, 0.05f, WavSynth.Wave.Sine, 5f),
        Cue.Arrive => WavSynth.Concat(WavSynth.Tone(660, 660, 0.08f), WavSynth.Tone(990, 990, 0.12f)),
        // You are about to walk into deadly water (WaterGuard): three fast falling notes.
        Cue.Edge => WavSynth.Concat(WavSynth.Tone(1000, 850, 0.05f, WavSynth.Wave.Square, 3f),
                                    WavSynth.Tone(750, 640, 0.05f, WavSynth.Wave.Square, 3f),
                                    WavSynth.Tone(560, 480, 0.05f, WavSynth.Wave.Square, 3f)),
        // An arena trap nearby: a low pulsing buzz (TrapWarning).
        Cue.Trap => WavSynth.Buzz(110f, 6f, 1f),
        // A weapon falling from the sky (BrawlersBlunder): a falling whistle.
        Cue.Drop => WavSynth.Tone(1400, 500, 0.35f, WavSynth.Wave.Sine, 2f),
        // You walked into something (WallBump): a short low thud.
        Cue.Bump => WavSynth.Tone(120, 60, 0.1f, WavSynth.Wave.Sine, 10f),
        // PathSounds: a way became blocked, opened up, or has a door.
        Cue.PathWall => WavSynth.DoubleKnock(),
        Cue.PathOpen => WavSynth.Air(),
        Cue.PathDoor => WavSynth.Bell(),
        // Turning past a compass point (Compass): a dry tick.
        Cue.Compass => WavSynth.Tone(1000, 900, 0.025f, WavSynth.Wave.Square, 12f),
        // The course of a fight (FightCues). An enemy died: a major chord, the opposite of Break's.
        Cue.Kill => WavSynth.Chord(new[] { 523.25f, 659.26f, 783.99f }, 0.45f, 5f),
        Cue.Down => WavSynth.Tone(260, 70, 0.25f, WavSynth.Wave.Sine, 5f),
        Cue.GetUp => WavSynth.Tone(120, 420, 0.2f, WavSynth.Wave.Sine, 3f),
        Cue.Behind => WavSynth.Concat(WavSynth.Tone(620, 620, 0.06f, WavSynth.Wave.Square, 3f), WavSynth.Silence(0.03f),
                                      WavSynth.Tone(470, 470, 0.09f, WavSynth.Wave.Square, 3f)),
        Cue.Hurt => WavSynth.Tone(160, 90, 0.2f, WavSynth.Wave.Square, 7f),
        Cue.Blocked => WavSynth.Chord(new[] { 880f, 1245f, 1865f }, 0.25f, 9f),
        // Two heartbeats, then a rest.
        Cue.LowHealth => WavSynth.Concat(WavSynth.Tone(70, 45, 0.14f, WavSynth.Wave.Sine, 5f), WavSynth.Silence(0.12f),
                                         WavSynth.Tone(60, 40, 0.16f, WavSynth.Wave.Sine, 5f), WavSynth.Silence(0.6f)),
        // The gun in your hand fired its last shot: two dry clicks.
        Cue.Empty => WavSynth.Concat(WavSynth.Tone(2500, 1200, 0.02f, WavSynth.Wave.Square, 10f), WavSynth.Silence(0.05f),
                                     WavSynth.Tone(1800, 900, 0.03f, WavSynth.Wave.Square, 10f)),
        // Ran out of stamina: a falling breath.
        Cue.Tired => WavSynth.Tone(500, 200, 0.35f, WavSynth.Wave.Sine, 2f),
        // You landed a hit: 2100 Hz with a 300 ms release.
        Cue.Hit => WavSynth.Tone(2100, 2100, 0.3f, WavSynth.Wave.Sine, 5f),
        // Your weapon broke: a G diminished chord (G4, B flat 4, D flat 5).
        Cue.Break => WavSynth.Chord(new[] { 392.00f, 466.16f, 554.37f }, 0.7f, 3.5f),
        // Deadly water or a big drop nearby: a continuous crackle (DangerProbe).
        Cue.Danger => WavSynth.Crackle(2f, 45f),
        _ => WavSynth.Tone(440, 440, 0.05f),
    };

    private static bool Load()
    {
        if (_loaded) return true;
        if (!Fmod.Ready) return false;
        _loaded = true;
        foreach (Cue c in Enum.GetValues(typeof(Cue)))
        {
            byte[] wav = null;
            var file = Path.Combine(SoundDir, c.ToString().ToLowerInvariant() + ".wav");
            try { if (File.Exists(file)) wav = File.ReadAllBytes(file); } catch { }
            var h = wav != null ? Fmod.Load(wav, Loops(c)) : IntPtr.Zero;
            if (h == IntPtr.Zero)
            {
                if (wav != null) Log.Warn("Cues", $"{file} could not be loaded, using the built-in sound");
                h = Fmod.Load(WavSynth.ToWav(Make(c)), Loops(c));
            }
            _sounds[c] = h;
        }
        Log.Info("Cues", "loaded");
        return true;
    }

    /// <summary>Plays a cue once; returns its channel (0 when nothing played).</summary>
    public static IntPtr Play(Cue cue, Placement p)
    {
        if (!Load()) return IntPtr.Zero;
        return Fmod.Play(_sounds[cue], p, Settings.CueVolume);
    }

    public static IntPtr Play2D(Cue cue, float volume = 1f) => Play(cue, new Placement(0f, volume, 1f));

    /// <summary>
    /// Keeps a looping cue playing with this placement, starting it if needed, and returns its
    /// channel. Pass the returned channel back in on the next call.
    /// </summary>
    public static IntPtr Loop(Cue cue, IntPtr channel, Placement p)
    {
        if (!Load()) return IntPtr.Zero;
        if (Fmod.IsPlaying(channel)) { Fmod.Apply(channel, p, Settings.CueVolume); return channel; }
        return Fmod.Play(_sounds[cue], p, Settings.CueVolume);
    }
}
