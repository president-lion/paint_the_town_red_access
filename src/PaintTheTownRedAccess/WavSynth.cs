namespace PaintTheTownRedAccess;

/// <summary>
/// Makes the mod's placeholder sounds as in-memory 16-bit mono WAV files, which FMOD
/// loads directly. A WAV of the same name in UserData\PaintTheTownRedAccess\sounds
/// replaces any of them. Pure logic - no Unity types - so it is unit tested.
/// </summary>
internal static class WavSynth
{
    public const int Rate = 44100;

    public enum Wave { Sine, Square, Noise }

    /// <summary>One tone (or a glide from f0 to f1) with a short attack and an exponential decay.</summary>
    public static float[] Tone(float f0, float f1, float seconds, Wave wave = Wave.Sine, float decay = 6f)
    {
        var n = (int)(Rate * seconds);
        var s = new float[n];
        var phase = 0.0;
        var rnd = new Random(1234);
        for (var i = 0; i < n; i++)
        {
            var t = (float)i / n;
            var f = f0 + (f1 - f0) * t;
            phase += 2 * Math.PI * f / Rate;
            var v = wave switch
            {
                Wave.Square => Math.Sin(phase) >= 0 ? 0.6f : -0.6f,
                Wave.Noise => (float)(rnd.NextDouble() * 2 - 1),
                _ => (float)Math.Sin(phase),
            };
            var attack = Math.Min(1f, i / (Rate * 0.004f));
            s[i] = v * attack * MathF.Exp(-decay * t);
        }
        return s;
    }

    public static float[] Concat(params float[][] parts)
    {
        var all = new List<float>();
        foreach (var p in parts) all.AddRange(p);
        return all.ToArray();
    }

    public static float[] Silence(float seconds) => new float[(int)(Rate * seconds)];

    /// <summary>
    /// A loopable buzz: a soft square wave with a tremolo. Whole cycles of both in the buffer,
    /// so the loop point is seamless.
    /// </summary>
    public static float[] Buzz(float freq, float tremolo, float seconds)
    {
        var n = (int)(Rate * seconds);
        var s = new float[n];
        var cycles = MathF.Round(freq * seconds) / seconds;
        var trem = MathF.Round(tremolo * seconds) / seconds;
        for (var i = 0; i < n; i++)
        {
            var t = (float)i / Rate;
            var v = MathF.Sin(2 * MathF.PI * cycles * t);
            v = MathF.Tanh(3f * v) * 0.6f; // rounded square
            var am = 0.55f + 0.45f * MathF.Sin(2 * MathF.PI * trem * t);
            s[i] = v * am;
        }
        return s;
    }

    /// <summary>
    /// Two quick dull knocks, each a low sine dropping in pitch with a soft click on top: a way
    /// is blocked. Two, because a single knock is already an enemy.
    /// </summary>
    public static float[] DoubleKnock()
    {
        var gap = (int)(Rate * 0.07f);
        var one = (int)(Rate * 0.09f);
        var s = new float[gap + one];
        for (var k = 0; k < 2; k++)
        {
            var rnd = new Random(7);
            double phase = 0, lp = 0;
            for (var i = 0; i < one; i++)
            {
                var t = (double)i / Rate;
                phase += 2 * Math.PI * (210 - 90 * t / 0.09) / Rate;
                lp += (rnd.NextDouble() * 2 - 1 - lp) * 0.25;
                s[k * gap + i] += (float)((Math.Sin(phase) * Math.Exp(-t * 45) * 0.7 + lp * Math.Exp(-t * 300) * 0.5) * Math.Min(1.0, i / 40.0));
            }
        }
        return s;
    }

    /// <summary>A soft rush of air that swells and fades: a way opens up.</summary>
    public static float[] Air()
    {
        var n = (int)(Rate * 0.16f);
        var s = new float[n];
        var rnd = new Random(11);
        double a = 0, b = 0;
        for (var i = 0; i < n; i++)
        {
            a += (rnd.NextDouble() * 2 - 1 - a) * 0.12; // low-pass
            b += (a - b) * 0.02;                        // its slow part, taken off: a band of hiss
            s[i] = (float)((a - b) * Math.Sin(Math.PI * i / n) * 1.6);
        }
        return s;
    }

    /// <summary>Two quick rising bell notes: a door.</summary>
    public static float[] Bell()
    {
        var note = (int)(Rate * 0.07f);
        var s = new float[note * 2 + (int)(Rate * 0.14f)];
        for (var k = 0; k < 2; k++)
        {
            var hz = k == 0 ? 988.0 : 1319.0;
            for (var i = 0; i < s.Length - k * note; i++)
            {
                var t = (double)i / Rate;
                s[k * note + i] += (float)((Math.Sin(2 * Math.PI * hz * t) + 0.3 * Math.Sin(2 * Math.PI * hz * 2.01 * t))
                                           * Math.Exp(-t * 18) * Math.Min(1.0, i / 60.0) * 0.3);
            }
        }
        return s;
    }

    /// <summary>Sine notes sounded together, with a short attack and an exponential decay.</summary>
    public static float[] Chord(float[] freqs, float seconds, float decay = 4f)
    {
        var n = (int)(Rate * seconds);
        var s = new float[n];
        foreach (var f in freqs)
        {
            var tone = Tone(f, f, seconds, Wave.Sine, decay);
            for (var i = 0; i < n; i++) s[i] += tone[i] / freqs.Length;
        }
        return s;
    }

    /// <summary>
    /// A loopable crackle like a fire or a Geiger counter: random short noise clicks of random
    /// loudness over a faint hiss. Played looped; FMOD pitch speeds it up.
    /// </summary>
    public static float[] Crackle(float seconds, float clicksPerSecond, int seed = 77)
    {
        var n = (int)(Rate * seconds);
        var s = new float[n];
        var rnd = new Random(seed);
        for (var i = 0; i < n; i++) s[i] = (float)(rnd.NextDouble() * 2 - 1) * 0.04f;
        var clicks = (int)(seconds * clicksPerSecond);
        for (var c = 0; c < clicks; c++)
        {
            var start = rnd.Next(n);
            var len = (int)(Rate * (0.001f + 0.004f * (float)rnd.NextDouble()));
            var amp = 0.3f + 0.7f * (float)rnd.NextDouble();
            for (var k = 0; k < len; k++)
            {
                // Wrap around so the loop point has no gap or seam.
                var i = (start + k) % n;
                s[i] += (float)(rnd.NextDouble() * 2 - 1) * amp * MathF.Exp(-5f * k / len);
            }
        }
        for (var i = 0; i < n; i++) s[i] = Math.Clamp(s[i], -1f, 1f);
        return s;
    }

    public static byte[] ToWav(float[] samples, float gain = 0.8f)
    {
        var data = samples.Length * 2;
        using var ms = new MemoryStream(44 + data);
        using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8.ToArray()); w.Write(36 + data); w.Write("WAVE"u8.ToArray());
        w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8.ToArray()); w.Write(data);
        foreach (var s in samples) w.Write((short)Math.Clamp(s * gain * short.MaxValue, short.MinValue, short.MaxValue));
        return ms.ToArray();
    }
}
