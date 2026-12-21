namespace PaintTheTownRedAccess;

/// <summary>
/// Turns the row of floor triangles an A* path runs through into the line you would walk.
/// The game's path only lists the triangles' centres, and an open floor is a few huge
/// triangles, so those centres can lie many metres off the way. Here a string is pulled tight
/// through the edges between the triangles (the funnel algorithm): straight where the floor is
/// open, bending only round corners. Heights are taken where the line crosses each edge, so
/// stairs come out right. No Unity types (unit tested).
/// </summary>
internal static class Corridor
{
    public readonly record struct P(float X, float Y, float Z);

    /// <summary>The edge between two triangles; <paramref name="From"/> is the centre of the one being left.
    /// A single point (a link between floors) has both ends the same.</summary>
    public readonly record struct Portal(P A, P B, P From);

    public const float Spacing = 1.25f;  // most between two points of the result
    public const float Inset = 0.2f;     // corners are passed this much wider than the floor's edge

    public static float Flat(P a, P b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    public static P Lerp(P a, P b, float t) =>
        new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);

    /// <summary>Walking length, seen from above.</summary>
    public static float Length(IReadOnlyList<P> pts)
    {
        var sum = 0f;
        for (var i = 1; i < pts.Count; i++) sum += Flat(pts[i - 1], pts[i]);
        return sum;
    }

    /// <summary>The part of an edge to walk through: left end, right end, a little in from both.</summary>
    public static (P Left, P Right) Narrow(Portal p)
    {
        P l = p.A, r = p.B;
        if (Side(p.From, r, l) > 0f) (l, r) = (r, l);
        var width = Flat(l, r);
        if (width < 1e-3f) return (l, r);
        var t = MathF.Min(Inset / width, 0.25f);
        return (Lerp(l, r, t), Lerp(l, r, 1f - t));
    }

    /// <summary>The walking line from start to end through the portals, in order.</summary>
    public static List<P> Pull(P start, P end, IReadOnlyList<Portal> portals)
    {
        var n = portals.Count;
        var left = new P[n + 1];
        var right = new P[n + 1];
        for (var i = 0; i < n; i++) (left[i], right[i]) = Narrow(portals[i]);
        left[n] = right[n] = end;

        // Corners the string bends at, with the portal each sits on.
        var corners = new List<(P At, int Portal)> { (start, -1) };
        P apex = start, l = start, r = start;
        int li = -1, ri = -1;
        for (var i = 0; i <= n; i++)
        {
            if (Side(apex, r, right[i]) <= 0f)
            {
                if (Same(apex, r) || Side(apex, l, right[i]) > 0f) { r = right[i]; ri = i; }
                else { Turn(l, li); i = li; continue; }
            }
            if (Side(apex, l, left[i]) >= 0f)
            {
                if (Same(apex, l) || Side(apex, r, left[i]) < 0f) { l = left[i]; li = i; }
                else { Turn(r, ri); i = ri; }
            }
        }
        corners.Add((end, n));

        void Turn(P at, int portal)
        {
            corners.Add((at, portal));
            apex = l = r = at;
            li = ri = portal;
        }

        var pts = new List<P> { start };
        for (var c = 1; c < corners.Count; c++)
        {
            var (a, from) = corners[c - 1];
            var (b, to) = corners[c];
            for (var i = from + 1; i < to; i++) Add(pts, Cross(a, b, left[i], right[i]));
            Add(pts, b, c == corners.Count - 1);
        }
        return pts;
    }

    /// <summary>Adds a point, filling long gaps; one on top of the last is left out unless it is the end.</summary>
    private static void Add(List<P> pts, P p, bool last = false)
    {
        var from = pts[^1];
        var d = Flat(from, p);
        if (d < 0.05f && !last) return;
        var steps = (int)MathF.Ceiling(d / Spacing);
        for (var i = 1; i < steps; i++) pts.Add(Lerp(from, p, (float)i / steps));
        pts.Add(p);
    }

    /// <summary>Where the line a-b crosses the edge l-r, on the edge.</summary>
    private static P Cross(P a, P b, P l, P r)
    {
        float dx = b.X - a.X, dz = b.Z - a.Z, ex = r.X - l.X, ez = r.Z - l.Z;
        var den = ex * dz - ez * dx;
        if (MathF.Abs(den) < 1e-6f) return Flat(a, l) <= Flat(a, r) ? l : r;
        var t = ((a.X - l.X) * dz - (a.Z - l.Z) * dx) / den;
        return Lerp(l, r, Math.Clamp(t, 0f, 1f));
    }

    /// <summary>Negative when c is to the left of a-b seen from above (Unity: +X right of +Z).</summary>
    private static float Side(P a, P b, P c) => (c.X - a.X) * (b.Z - a.Z) - (b.X - a.X) * (c.Z - a.Z);

    private static bool Same(P a, P b) => Flat(a, b) < 1e-3f;
}
