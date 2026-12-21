namespace PaintTheTownRedAccess;

/// <summary>How a cue is played: stereo pan, volume and pitch.</summary>
internal readonly struct Placement
{
    public readonly float Pan, Volume, Pitch;
    public Placement(float pan, float volume, float pitch) { Pan = pan; Volume = volume; Pitch = pitch; }
}

/// <summary>
/// Positional maths relative to where the player faces. Inputs are an offset already
/// expressed in the player's frame: right (metres to the right) and forward (metres ahead).
/// Pure logic - no Unity types - so it is unit tested.
/// </summary>
internal static class Spatial
{
    /// <summary>0 = ahead, 1 = ahead right, 2 = right ... 7 = ahead left.</summary>
    public static int Sector(float right, float forward)
    {
        var angle = MathF.Atan2(right, forward) * 180f / MathF.PI; // 0 ahead, 90 right
        if (angle < 0) angle += 360f;
        return (int)MathF.Round(angle / 45f) % 8;
    }

    public static string Direction(float right, float forward) => Strings.Directions[Sector(right, forward)];

    /// <summary>The nearest of the eight compass points to a yaw: 0 north (yaw 0), 2 east ... 7 north west.</summary>
    public static int Point(float yaw) => (int)MathF.Round(Turn(yaw) / 45f) % 8;

    public static string CompassPoint(float yaw) => Strings.CompassPoints[Point(yaw)];

    /// <summary>"north east, 47 degrees".</summary>
    public static string Compass(float yaw) =>
        string.Format(Strings.Facing, CompassPoint(yaw), (int)MathF.Round(Turn(yaw)) % 360);

    /// <summary>The compass point a turn from one yaw to another just reached or passed, or -1.</summary>
    public static int Crossed(float from, float to)
    {
        from = Turn(from);
        var turned = Turn(to - from);
        if (turned > 180f) turned -= 360f;
        if (turned == 0f) return -1;
        var end = from + turned;
        var point = turned > 0f ? MathF.Floor(end / 45f) : MathF.Ceiling(end / 45f);
        var passed = turned > 0f ? point * 45f > from : point * 45f < from;
        return passed ? (((int)point % 8) + 8) % 8 : -1;
    }

    private static float Turn(float yaw) => ((yaw % 360f) + 360f) % 360f;

    /// <summary>Spoken distance in whole metres; under a metre is "close".</summary>
    public static string Distance(float metres) =>
        metres < 1f ? Strings.Close : string.Format(metres < 1.5f ? Strings.Metre : Strings.Metres, (int)MathF.Round(metres));

    /// <summary>"above" / "below" when the height difference matters, else empty.</summary>
    public static string Height(float up) => up > 1.5f ? Strings.Above : up < -1.5f ? Strings.Below : "";

    /// <summary>
    /// Pan follows the left/right angle; things behind are played lower and a little quieter
    /// so ahead and behind sound different on headphones; volume falls with distance.
    /// </summary>
    public static Placement Place(float right, float forward, float range)
    {
        var dist = MathF.Sqrt(right * right + forward * forward);
        var pan = dist < 0.01f ? 0f : Math.Clamp(right / dist, -1f, 1f);
        var near = range <= 0 ? 1f : Math.Clamp(1f - dist / range, 0f, 1f);
        var volume = 0.2f + 0.8f * near * near;
        var pitch = 1f;
        if (forward < 0)
        {
            var behind = dist < 0.01f ? 0f : -forward / dist; // 0 at the side, 1 straight behind
            pitch = 1f - 0.25f * behind;
            volume *= 1f - 0.2f * behind;
        }
        return new Placement(pan, volume, pitch);
    }

    /// <summary>Seconds between radar pings: quick when close, slow at the edge of range.</summary>
    public static float PingInterval(float dist, float range)
    {
        var t = range <= 0 ? 1f : Math.Clamp(dist / range, 0f, 1f);
        return 0.2f + 1.0f * t;
    }
}
