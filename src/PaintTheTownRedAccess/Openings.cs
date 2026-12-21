using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// The ways you can walk from here, and which of them lead somewhere new.
///   J        says up to five, relative to where you face, unexplored ones first:
///            "open: ahead left, 14 metres, to kitchen, unexplored; behind, 6 metres"
///   K        turns you to face the best one and says it; again for the next, Shift+K for the one before
/// Distances are for the player's body, not a line of sight: 144 body-wide casts at knee and
/// chest height, stepping up stairs and kerbs (PathSounds.FreeWalk), so a counter or railing you
/// could see over does not count as open. A way is cut short at deadly water or a drop.
/// WayFinder picks the ways and remembers the ground covered since the level loaded.
/// </summary>
internal static class Openings
{
    private const int Rays = 144;
    private const float MaxDist = 30f;
    private const float MinOpen = 3f;
    private const float DropCheck = 6f;     // past this, lower ground may just be stairs or a ramp down
    private const float CycleFor = 15f, CycleWithin = 1.5f;

    private readonly record struct Found(float Yaw, float Dist, bool Narrow, bool New, string To);

    private static readonly WayFinder.Trail _trail = new();
    private static float _nextMark, _listAt = -100f;
    private static List<Found> _list = new();
    private static Vector3 _listFrom;
    private static int _index;

    public static void OnSceneLoaded()
    {
        _trail.Clear();
        _list.Clear();
        _listAt = -100f;
    }

    /// <summary>Remembers where the player walks.</summary>
    public static void Tick()
    {
        var now = Time.unscaledTime;
        if (now < _nextMark || !Game.InPlay) return;
        _nextMark = now + 0.2f;
        var pos = Game.Player.transform.position;
        _trail.Mark(pos.x, pos.y, pos.z);
    }

    public static void Say()
    {
        var view = Game.View;
        if (!Game.InPlay || view == null) return;
        var found = Look();
        if (found.Count == 0) { Speech.Say(Strings.WallsAllRound); return; }
        var parts = found.Take(5).Select(o =>
        {
            var a = (o.Yaw - view.eulerAngles.y) * Mathf.Deg2Rad;
            return $"{Spatial.Direction(Mathf.Sin(a), Mathf.Cos(a))}, {Details(o)}";
        });
        Speech.Say(string.Format(Strings.OpenWays, string.Join("; ", parts)));
    }

    /// <summary>Turns to the next open way. The list is kept while you stand still, so presses step through it.</summary>
    public static void Face(int step)
    {
        if (!Game.InPlay) return;
        var p = Game.Player;
        var now = Time.unscaledTime;
        var pos = p.transform.position;
        if (_list.Count == 0 || now - _listAt > CycleFor || (pos - _listFrom).sqrMagnitude > CycleWithin * CycleWithin)
        {
            _list = Look();
            _listFrom = pos;
            _index = step > 0 ? 0 : _list.Count - 1;
        }
        else _index = (_index + step + _list.Count) % _list.Count;
        _listAt = now;
        if (_list.Count == 0) { Speech.Say(Strings.WallsAllRound); return; }

        var o = _list[_index];
        AutoWalk.Stop();
        p.SetRotation(Quaternion.Euler(0f, o.Yaw, 0f));
        Speech.Say(string.Format(Strings.ScanItem, $"{Spatial.CompassPoint(o.Yaw)}, {Details(o)}", _index + 1, _list.Count));
    }

    private static string Details(Found o) =>
        (o.Dist >= MaxDist ? Strings.Far : Spatial.Distance(o.Dist)) +
        (o.To == null ? "" : ", " + string.Format(Strings.LeadsTo, o.To)) +
        (o.Narrow ? ", " + Strings.Narrow : "") + (o.New ? ", " + Strings.Unexplored : "");

    /// <summary>Every way from here, unexplored first, then farthest first. Rays are fixed to the compass.</summary>
    private static List<Found> Look()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var pos = Game.Player.transform.position;
        var feet = Game.Feet(pos);
        var dist = new float[Rays];
        for (var i = 0; i < Rays; i++) dist[i] = PathSounds.FreeWalk(feet, Dir(i), MaxDist);

        var found = new List<Found>();
        foreach (var w in WayFinder.Find(dist, MinOpen))
        {
            var dir = Dir(w.Ray);
            var far = w.Dist;
            for (var at = 1f; at < far; at += 1f)
            {
                var what = DangerProbe.Ahead(pos, dir, at);
                if (what == null || (what == "drop" && at > DropCheck)) continue;
                far = at - 1f;
                break;
            }
            if (far < MinOpen) continue;
            found.Add(new Found(w.Ray * 360f / Rays, far, w.Narrow, _trail.Unexplored(pos.x, pos.y, pos.z, dir.x, dir.z, far),
                Places.LeadsTo(dir, far)));
        }
        found = found.OrderByDescending(o => o.New).ThenByDescending(o => o.Dist).ToList();
        Log.Info("Openings", $"at {pos}, {clock.ElapsedMilliseconds} ms: " +
                             string.Join(" | ", found.Select(o => $"yaw {o.Yaw:0} {o.Dist:0.0} m{(o.Narrow ? " narrow" : "")}{(o.New ? " new" : "")}")));
        return found;
    }

    private static Vector3 Dir(int ray)
    {
        var a = ray * 2f * Mathf.PI / Rays;
        return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
    }
}
