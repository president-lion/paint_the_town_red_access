namespace PaintTheTownRedAccess;

/// <summary>
/// Picks the separate open ways out of a ring of walking distances, and remembers where the
/// player has been. No Unity types: unit tested. Openings feeds it.
/// </summary>
internal static class WayFinder
{
    /// <summary>One way to go: ray index (its middle), metres to walk, and whether it is a narrow gap.</summary>
    public readonly record struct Way(int Ray, float Dist, bool Narrow);

    private const float Apart = 40f;        // degrees: closer than this is the same way, unless something stands between
    private const float PeakWithin = 15f;   // a way is the farthest direction for this far to either side
    private const float NarrowBelow = 15f;

    /// <summary>
    /// The ways in a ring of distances (ray 0 first, evenly spaced round the circle), farthest
    /// first. A way is a peak in distance of at least <paramref name="min"/>. A second peak close
    /// to a farther one only counts when a jamb or corner stands between them.
    /// </summary>
    public static List<Way> Find(float[] dist, float min)
    {
        var n = dist.Length;
        var step = 360f / n;
        var peak = (int)MathF.Round(PeakWithin / step);
        var ways = new List<Way>();
        var taken = new List<int>();
        foreach (var i in Enumerable.Range(0, n).Where(i => dist[i] >= min).OrderByDescending(i => dist[i]))
        {
            var top = true;
            for (var k = -peak; k <= peak && top; k++)
            {
                if (dist[At(i + k)] <= dist[i]) continue;
                // Something farther close by: only a rival when the way to it is open too.
                top = LowestBetween(i, At(i + k)) < dist[i] * 0.7f;
            }
            if (!top || taken.Any(t => Gap(i, t) * step < Apart && LowestBetween(i, t) >= dist[i] * 0.7f)) continue;
            taken.Add(i);

            // Aim for the middle of the gap, not its edge.
            var limit = (int)(20f / step);
            int lo = 0, hi = 0;
            while (lo < limit && dist[At(i - lo - 1)] >= dist[i] * 0.9f) lo++;
            while (hi < limit && dist[At(i + hi + 1)] >= dist[i] * 0.9f) hi++;
            var mid = At(i + (int)MathF.Round((hi - lo) / 2f, MidpointRounding.ToZero));

            var width = 1;
            for (var k = 1; k < n && dist[At(i + k)] >= min; k++) width++;
            for (var k = 1; k < n && dist[At(i - k)] >= min; k++) width++;
            ways.Add(new Way(mid, dist[mid], width * step <= NarrowBelow));
        }
        return ways;

        int At(int i) => ((i % n) + n) % n;
        int Gap(int a, int b) { var d = Math.Abs(a - b); return Math.Min(d, n - d); }
        float LowestBetween(int a, int b)
        {
            var dir = At(b - a) <= n / 2 ? 1 : -1;
            var low = float.MaxValue;
            for (var i = a; i != b; i = At(i + dir)) low = Math.Min(low, dist[i]);
            return Math.Min(low, dist[b]);
        }
    }

    /// <summary>The ground the player has covered in this level.</summary>
    public sealed class Trail
    {
        private const float Cell = 1.5f, Near = 3f, SameFloor = 2.5f;
        private readonly Dictionary<(int, int), List<float>> _cells = new();

        public void Clear() => _cells.Clear();

        public void Mark(float x, float y, float z)
        {
            var key = Key(x, z);
            if (!_cells.TryGetValue(key, out var floors)) _cells[key] = floors = new List<float>();
            if (!floors.Any(f => Math.Abs(f - y) < 1f)) floors.Add(y);
        }

        /// <summary>The player has been within a few metres of this spot, on this floor.</summary>
        public bool Been(float x, float y, float z)
        {
            var (cx, cz) = Key(x, z);
            var r = (int)(Near / Cell);
            for (var dx = -r; dx <= r; dx++)
                for (var dz = -r; dz <= r; dz++)
                    if (dx * dx + dz * dz <= r * r && _cells.TryGetValue((cx + dx, cz + dz), out var floors) &&
                        floors.Any(f => Math.Abs(f - y) < SameFloor)) return true;
            return false;
        }

        /// <summary>
        /// Whether walking this way (unit direction) leads to new ground: under two thirds of it,
        /// past the first steps, is near where the player has already been.
        /// </summary>
        public bool Unexplored(float x, float y, float z, float dirX, float dirZ, float dist)
        {
            int seen = 0, all = 0;
            for (var at = Math.Min(4.5f, dist); at <= dist; at += Cell)
            {
                all++;
                if (Been(x + dirX * at, y, z + dirZ * at)) seen++;
            }
            return seen * 3 < all * 2;
        }

        private static (int, int) Key(float x, float z) => ((int)MathF.Floor(x / Cell), (int)MathF.Floor(z / Cell));
    }
}
