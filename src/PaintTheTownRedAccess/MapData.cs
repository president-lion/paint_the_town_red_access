namespace PaintTheTownRedAccess;

/// <summary>
/// The named places of the fixed levels and the ways between them, by scene name. The tables are
/// in MapData.Levels.cs. No Unity types: unit tested. Places feeds it.
/// </summary>
internal static partial class MapData
{
    public const string Cell = "cell";

    /// <summary>A box in level coordinates, and a clear spot on its floor to walk to.</summary>
    public readonly record struct Place(string Name, float X0, float Y0, float Z0, float X1, float Y1, float Z1,
                                        float X, float Y, float Z)
    {
        // Feet may be a little under the box's floor; its ceiling must leave room for a body.
        public bool Holds(float x, float y, float z, float margin) =>
            x >= X0 - margin && x <= X1 + margin && z >= Z0 - margin && z <= Z1 + margin && y >= Y0 - 0.7f && y <= Y1 - 0.8f;
    }

    /// <summary>Where two places meet: the middle of the opening, on the floor, and its width.</summary>
    public readonly record struct Way(int A, int B, float X, float Y, float Z, float Width);

    /// <summary>Places are ordered so that the more exact one comes first where boxes overlap.</summary>
    public sealed record Map(Place[] Places, Way[] Ways)
    {
        /// <summary>
        /// The place these feet are in, -1 for none. <paramref name="current"/> is kept until you are
        /// half a metre outside it, so standing in a doorway does not flip between two names.
        /// </summary>
        public int At(float x, float y, float z, int current = -1)
        {
            var found = Array.FindIndex(Places, p => p.Holds(x, y, z, 0f));
            if (current >= 0 && current != found && Places[current].Holds(x, y, z, 0.5f) &&
                (found < 0 || !Places[found].Holds(x, y, z, -0.5f))) return current;
            return found >= 0 ? found : Array.FindIndex(Places, p => p.Holds(x, y, z, 1f));
        }

        /// <summary>The first other place reached by walking this way (unit direction) for so many metres, -1 for none.</summary>
        public int LeadsTo(int from, float x, float y, float z, float dirX, float dirZ, float dist)
        {
            var best = -1;
            var nearest = dist + 1f;
            foreach (var w in Ways)
            {
                if (from < 0 || (w.A != from && w.B != from) || Math.Abs(w.Y - y) > 1.5f) continue;
                var along = (w.X - x) * dirX + (w.Z - z) * dirZ;
                var aside = Math.Abs((w.X - x) * dirZ - (w.Z - z) * dirX);
                if (along < 0f || along >= nearest || aside > Math.Max(0.7f, w.Width / 2f)) continue;
                nearest = along;
                best = w.A == from ? w.B : w.A;
            }
            if (best >= 0) return best;
            var end = At(x + dirX * dist, y, z + dirZ * dist);
            return end == from ? -1 : end;
        }
    }

    public static Map For(string scene) => scene != null && Maps.TryGetValue(scene, out var m) ? m : null;
}
