using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// Path sounds (Setsuna's wall radar, for first person). While you move, a sound for each of the
/// four directions around you when what lies that way changes: a double knock when it becomes
/// blocked, a rush of air when it opens up, a chime for a door. Panned left and right, lower for
/// behind. While you turn, only straight ahead sounds, so sweeping round finds the gaps.
/// PathLogic decides what sounds; this measures and plays.
///
/// Free walking is a body-wide cast at knee and chest height (AutoWalk.Free) that steps up over
/// stairs and kerbs, cut short at deadly water or a big drop (DangerProbe.Ahead) so those never
/// count as open. Quiet during auto-walk and while someone within 3 m is fighting you.
/// N turns it on and off, Shift+N says the four directions. Logs "[Paths]".
/// </summary>
internal static class PathSounds
{
    private const float Look = 3.5f;            // free walking is measured this far
    private const float LookEvery = 0.1f;       // seconds between looks while walking
    private const float LookTurning = 0.033f;   // and while turning (one direction only)
    private const float TurnRate = 25f;         // degrees per second that count as turning
    private const float SnapRate = 700f;        // faster than any key turn: Z, V or a respawn
    private const float TurnSettle = 0.15f;
    private const float Doorstep = 1.5f;        // the door's own frame may be solid, the way to it must not be
    private const float FightRange = 3f;
    private const float StepUp = 0.5f;          // a rise walked over: stairs, kerbs, ramps

    private static readonly PathLogic _logic = new();
    private static readonly float[] _free = new float[4];
    private static readonly float[] _door = new float[4];
    private static readonly Vector3[] _dirs = new Vector3[4];
    private static readonly List<Transform> _doors = new();
    private static readonly Queue<(float At, Vector3 Pos)> _trail = new();
    private static readonly List<(float At, int Dir, PathLogic.Reading Reading)> _queue = new();

    private static float _nextLook, _lastLook, _turnUntil, _doorsAt = -100f, _fightAt;
    private static float _yaw;
    private static Vector3 _last;
    private static bool _active, _fighting;
    private static int _logged;

    public static void OnSceneLoaded()
    {
        Off();
        _doors.Clear();
        _doorsAt = -100f;
        _logged = 0;
    }

    public static void Toggle()
    {
        Settings.PathSounds = !Settings.PathSounds;
        Speech.Say(Settings.PathSounds ? Strings.PathsOn : Strings.PathsOff);
    }

    public static void Tick()
    {
        var now = Time.unscaledTime;
        if (!Settings.PathSounds || !Game.InPlay || Game.ModMenuBlocking || AutoWalk.Walking) { Off(); return; }
        PlayQueued(now);
        if (now < _nextLook) return;

        var p = Game.Player;
        var view = Game.View;
        if (view == null || !Basis(view)) return;
        if (InFight(p, now)) { Off(); return; }

        var pos = p.transform.position;
        var yaw = view.eulerAngles.y;
        if (_active)
        {
            var rate = Mathf.Abs(Mathf.DeltaAngle(_yaw, yaw)) / Mathf.Max(0.001f, now - _lastLook);
            if (rate > SnapRate || (pos - _last).sqrMagnitude > 9f) _active = false;
            else if (rate > TurnRate) _turnUntil = now + TurnSettle;
        }
        if (!_active)
        {
            _logic.Reset();
            _trail.Clear();
            _queue.Clear();
            _turnUntil = 0f;
            _active = true;
        }
        _yaw = yaw;
        _last = pos;
        _lastLook = now;
        var turning = now < _turnUntil;
        _nextLook = now + (turning ? LookTurning : LookEvery);

        Measure(pos, turning ? 1 : 4, now);
        var cues = _logic.Update(now, _free, _door, MovingAway(now, pos), turning);
        for (var i = 0; i < cues.Count; i++) _queue.Add((now + i * 0.09f, cues[i].Dir, cues[i].Reading));
        PlayQueued(now);
    }

    /// <summary>Shift+N: the four directions right now, in words.</summary>
    public static void Describe()
    {
        var p = Game.Player;
        var view = Game.View;
        if (!Game.InPlay || p == null || view == null || !Basis(view)) return;
        Measure(p.transform.position, 4, Time.unscaledTime);
        var by = new Dictionary<PathLogic.Reading, List<string>>();
        var tight = new List<string>();
        for (var d = 0; d < 4; d++)
        {
            var name = Strings.Directions[d * 2];
            var r = PathLogic.Read(PathLogic.Reading.Unknown, _free[d], _door[d]);
            if (r == PathLogic.Reading.Wall && _free[d] >= PathLogic.WallWithin) { tight.Add(name); continue; }
            if (!by.TryGetValue(r, out var list)) by[r] = list = new List<string>();
            list.Add(name);
        }
        Speech.Say(Strings.PathsAround(Get(PathLogic.Reading.Open), Get(PathLogic.Reading.Door), tight, Get(PathLogic.Reading.Wall)));
        Log.Info("Paths", $"asked at {p.transform.position} yaw {view.eulerAngles.y:0}: {Numbers(4)}");

        List<string> Get(PathLogic.Reading r) => by.TryGetValue(r, out var l) ? l : new List<string>();
    }

    private static void Off()
    {
        _active = false;
        _queue.Clear();
    }

    /// <summary>Ahead, right, behind, left on the ground, from where the camera faces.</summary>
    private static bool Basis(Transform view)
    {
        var fwd = view.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-4f) return false;
        fwd.Normalize();
        var right = new Vector3(fwd.z, 0f, -fwd.x);
        _dirs[0] = fwd; _dirs[1] = right; _dirs[2] = -fwd; _dirs[3] = -right;
        return true;
    }

    /// <summary>Fills _free and _door for the first <paramref name="count"/> directions.</summary>
    private static void Measure(Vector3 pos, int count, float now)
    {
        var feet = Game.Feet(pos);
        for (var d = 0; d < count; d++)
        {
            var free = FreeWalk(feet, _dirs[d]);
            for (var at = 1f; at <= 3f && at < free; at += 1f)
                if (DangerProbe.Ahead(pos, _dirs[d], at) != null) { free = at - 1f; break; }
            _free[d] = free;
            _door[d] = float.MaxValue;
        }

        if (now - _doorsAt > 3f) { _doorsAt = now; FindDoors(); }
        foreach (var t in _doors)
        {
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            var to = t.position - pos;
            if (Mathf.Abs(to.y) > 2.5f) continue;
            to.y = 0f;
            var dist = to.magnitude;
            if (dist > PathLogic.DoorKeep) continue;
            var best = 0;
            for (var d = 1; d < 4; d++) if (Vector3.Dot(to, _dirs[d]) > Vector3.Dot(to, _dirs[best])) best = d;
            if (best >= count) continue;
            if (dist > Doorstep && AutoWalk.Free(feet, to / dist, dist) < dist - Doorstep) continue;
            _door[best] = Mathf.Min(_door[best], dist);
        }
    }

    /// <summary>
    /// How far the body can walk this way, up to <paramref name="max"/>. When the cast stops at something, the floor
    /// just past the stop is checked: a rise of a step or less is stairs or a kerb, so the walk
    /// goes on from up there. A table or counter rises further than that and stays a stop.
    /// </summary>
    internal static float FreeWalk(Vector3 feet, Vector3 dir, float max = Look)
    {
        var total = 0f;
        for (var i = 0; i < 12; i++)
        {
            var left = max - total;
            var d = AutoWalk.Free(feet, dir, left);
            total += d;
            if (d >= left - 0.01f) return max;
            var on = feet + dir * (d + AutoWalk.Radius() + 0.1f);
            var top = on.y + 1.1f;
            var floor = FloorBelow(new Vector3(on.x, top, on.z), 1.6f);
            if (floor == float.MinValue) return total;
            var rise = floor - feet.y;
            if (rise < 0.05f || rise > StepUp) return total;
            // Stay just short of it: a cast that starts touching something ignores it (Free), and
            // would go straight through a wall standing on the step.
            var back = Mathf.Min(d, 0.05f);
            feet += dir * (d - back);
            total -= back;
            feet.y = floor;
        }
        return total;
    }

    /// <summary>Height of the highest solid surface below a point, float.MinValue for none.</summary>
    private static float FloorBelow(Vector3 from, float depth)
    {
        var hits = Physics.RaycastAll(from, Vector3.down, depth, DangerProbe.SolidMask, QueryTriggerInteraction.Ignore);
        var best = float.MinValue;
        if (hits == null) return best;
        foreach (var h in hits)
            if (h.normal.y > 0.5f && h.point.y > best && DangerProbe.IsSolid(h.collider)) best = h.point.y;
        return best;
    }

    private static void FindDoors()
    {
        _doors.Clear();
        foreach (var x in UnityEngine.Object.FindObjectsOfType<Door>()) if (x != null) _doors.Add(x.transform);
        foreach (var x in UnityEngine.Object.FindObjectsOfType<DoorController>()) if (x != null) _doors.Add(x.transform);
        foreach (var x in UnityEngine.Object.FindObjectsOfType<BeneathExitDoor>()) if (x != null) _doors.Add(x.transform);
        foreach (var x in UnityEngine.Object.FindObjectsOfType<BeneathLevelExit>()) if (x != null) _doors.Add(x.transform);
    }

    /// <summary>Someone on their feet within FightRange is after the player (checked five times a second).</summary>
    internal static bool InFight(PTTRPlayer p, float now)
    {
        if (now < _fightAt) return _fighting;
        _fightAt = now + 0.2f;
        _fighting = false;
        var list = CharacterManager.enemies;
        if (list == null) return false;
        var from = p.transform.position;
        for (var i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (e == null || !e.isActiveAndEnabled) continue;
            var to = e.transform.position - from;
            if (Mathf.Abs(to.y) > 2.5f || to.x * to.x + to.z * to.z > FightRange * FightRange) continue;
            if (e.IsDead() || e.IsDown() || !e.IsFightingPlayer()) continue;
            _fighting = true;
            break;
        }
        return _fighting;
    }

    /// <summary>The direction the player is walking away from, or -1 when standing about.</summary>
    private static int MovingAway(float now, Vector3 pos)
    {
        _trail.Enqueue((now, pos));
        while (_trail.Count > 1 && now - _trail.Peek().At > 0.35f) _trail.Dequeue();
        var first = _trail.Peek();
        var moved = pos - first.Pos;
        moved.y = 0f;
        var dt = now - first.At;
        if (dt < 0.2f || moved.magnitude / dt < 1f) return -1;
        moved.Normalize();
        for (var d = 0; d < 4; d++) if (Vector3.Dot(moved, _dirs[d]) < -0.7f) return d;
        return -1;
    }

    private static void PlayQueued(float now)
    {
        for (var i = 0; i < _queue.Count; i++)
        {
            var (at, dir, reading) = _queue[i];
            if (now < at) continue;
            _queue.RemoveAt(i--);
            var cue = reading == PathLogic.Reading.Wall ? Cues.Cue.PathWall
                    : reading == PathLogic.Reading.Door ? Cues.Cue.PathDoor : Cues.Cue.PathOpen;
            var pan = dir == PathLogic.Right ? 0.9f : dir == PathLogic.Left ? -0.9f : 0f;
            var pitch = dir == PathLogic.Behind ? 0.8f : dir == PathLogic.Ahead ? 1.1f : 1f;
            Cues.Play(cue, new Placement(pan, 0.7f, pitch));
            if (_logged++ < 80) Log.Info("Paths", $"{reading} {Strings.Directions[dir * 2]} at {_last} yaw {_yaw:0}: {Numbers(4)}");
        }
    }

    private static string Numbers(int count)
    {
        var parts = new string[count];
        for (var d = 0; d < count; d++)
            parts[d] = $"{Strings.Directions[d * 2]} {_free[d]:0.0}{(_door[d] < 100f ? $" door {_door[d]:0.0}" : "")}";
        return string.Join(", ", parts);
    }
}
