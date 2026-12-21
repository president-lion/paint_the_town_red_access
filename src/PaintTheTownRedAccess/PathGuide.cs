using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// Turns a beacon target into a point to walk toward along the game's own A* graph (the one
/// enemies path on), so the beacon leads round walls and out through doorways - for example
/// out of the Prison start cell, whose only exit is a narrow gap in the bars - instead of
/// pointing straight through them.
///
/// The walking line comes from Route (polled, as BlockUntilCalculated is stripped). The old line
/// is kept until a new one arrives, so a replan never leaves a gap. Progress along the path only moves forward
/// (a small window from the last nearest point), so a U-shaped route past a thin wall cannot
/// jump to the far leg. The steer point is the farthest of the next few path points within
/// 10 m that can be seen from the player; with none visible it is the first point at least
/// 1 m further along the path - never the target through a wall. Heights are measured from
/// the floor (Game.Feet), not the player transform (which is ~1 m up).
/// With no graph or a failed path it falls back to the target itself.
/// </summary>
internal static class PathGuide
{
    private const float ReplanEvery = 0.6f;
    private const float MaxSteer = 10f;
    private const float ChestHeight = 1.2f;
    private const float KneeHeight = 0.65f;  // above the controller step height, so steps and sills do not count
    private const int MaxCandidates = 8;     // visibility tests per steer, farthest first
    private const int Window = 8;            // how far ahead along the path "nearest" may move per steer

    private static readonly List<Vector3> _points = new();
    private static Route _pending;
    private static float _nextPlan;
    private static Vector3 _goal;
    private static int _nearest;
    private static int _logged, _loggedErr;

    /// <summary>Total walking distance left along the current path, or -1 when there is none.</summary>
    public static float Remaining { get; private set; } = -1f;

    /// <summary>The level has no A* graph: straight-line distance is all there is.</summary>
    public static bool NoGraph => AstarPath.active == null;

    public static void OnSceneLoaded() { Reset(); _logged = _loggedErr = 0; }

    public static void Reset()
    {
        _points.Clear();
        _pending = null;
        _nextPlan = 0f;
        _nearest = 0;
        Remaining = -1f;
    }

    /// <summary>Asks for a fresh path now, keeping the current one until it arrives.</summary>
    public static void Replan() => _nextPlan = 0f;

    /// <summary>Starts from a route already worked out (V compares several before choosing).</summary>
    public static void Use(Vector3 goal, List<Vector3> points)
    {
        Reset();
        _goal = goal;
        _points.AddRange(points);
        _nextPlan = Time.unscaledTime + ReplanEvery;
    }

    /// <summary>The point to head for now to reach <paramref name="goal"/>.</summary>
    /// <param name="clearance">0 for a thin sight line; the body radius for the beacon, V and auto-walk,
    /// which then also needs a clear line at knee height so it does not cut corners into door frames.</param>
    public static Vector3 Steer(Vector3 from, Vector3 goal, float clearance = 0f)
    {
        if ((goal - _goal).sqrMagnitude > 4f) { Reset(); _goal = goal; }
        Poll(from, goal);
        if (_points.Count < 2) { Remaining = -1f; return goal; }

        var feet = Game.Feet(from);
        // Nearest point, searched forward from the last one (and a little back), at the same floor.
        var lo = Math.Max(0, _nearest - 2);
        var hi = Math.Min(_points.Count - 1, _nearest + Window);
        var nearest = _nearest;
        var best = float.MaxValue;
        for (var i = lo; i <= hi; i++)
        {
            if (Mathf.Abs(_points[i].y - feet.y) > 1.5f) continue;
            var d = Flat(_points[i] - from).sqrMagnitude;
            if (d < best) { best = d; nearest = i; }
        }
        _nearest = nearest;

        // Fallback: the first point at least 1 m further along the path.
        var along = 0f;
        var fallback = _points.Count - 1;
        for (var i = nearest + 1; i < _points.Count; i++)
        {
            along += Flat(_points[i] - _points[i - 1]).magnitude;
            if (along >= 1f) { fallback = i; break; }
        }
        var steer = _points[fallback];
        // At the end of the route the thing itself is what is left (on a table, just off the graph).
        if (Flat(_points[^1] - from).magnitude < 0.75f && Mathf.Abs(_points[^1].y - feet.y) < 1.5f)
        {
            Remaining = Mathf.Max(0.01f, Flat(goal - from).magnitude);
            return goal;
        }

        var chest = feet + Vector3.up * ChestHeight;
        var knee = feet + Vector3.up * KneeHeight;
        var tried = 0;
        for (var i = _points.Count - 1; i > nearest && tried < MaxCandidates; i--)
        {
            var p = _points[i];
            if (Flat(p - from).magnitude > MaxSteer) continue;
            tried++;
            if (!CanSee(chest, p + Vector3.up * ChestHeight, clearance)) continue;
            if (clearance > 0f && !CanSee(knee, p + Vector3.up * KneeHeight, clearance)) continue;
            steer = p;
            break;
        }

        var rest = Flat(_points[Math.Min(nearest + 1, _points.Count - 1)] - from).magnitude;
        for (var i = nearest + 1; i < _points.Count - 1; i++) rest += Flat(_points[i + 1] - _points[i]).magnitude;
        Remaining = rest;
        return steer;
    }

    private static void Poll(Vector3 from, Vector3 goal)
    {
        if (_pending != null)
        {
            if (!_pending.Done) return;
            var done = _pending;
            _pending = null;
            _points.Clear();
            _nearest = 0;
            if (done.Error != null)
            {
                if (_loggedErr++ < 10) Log.Info("Path", "no path: " + done.Error);
                return;
            }
            _points.AddRange(done.Points());
            if (_logged++ < 20) Log.Info("Path", $"{_points.Count} points, {Route.Length(_points):0.0} m from {from} to {goal}");
            return;
        }
        var now = Time.unscaledTime;
        if (now < _nextPlan) return;
        _nextPlan = now + ReplanEvery;
        _pending = Route.Ask(from, goal);
        if (_pending == null && _loggedErr++ < 3) Log.Info("Path", "no A* graph in this level");
    }

    private static bool CanSee(Vector3 a, Vector3 b, float radius = 0f)
    {
        var d = b - a;
        var hits = radius > 0f
            ? Physics.SphereCastAll(a, radius, d.normalized, d.magnitude, DangerProbe.SolidMask, QueryTriggerInteraction.Ignore)
            : Physics.RaycastAll(a, d.normalized, d.magnitude, DangerProbe.SolidMask, QueryTriggerInteraction.Ignore);
        if (hits == null) return true;
        foreach (var h in hits)
        {
            var c = h.collider;
            if (c == null) continue;
            if (radius > 0f && h.distance <= 0f) continue; // already touching at the start (floor, wall beside you)
            var rb = c.attachedRigidbody;
            if (rb != null && !rb.isKinematic) continue;
            if (c.GetComponentInParent<Enemy>() != null || c.GetComponentInParent<PTTRPlayer>() != null) continue;
            return false;
        }
        return true;
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
