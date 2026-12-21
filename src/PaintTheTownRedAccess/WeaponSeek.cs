using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// V: get a weapon fast. Picks the loose weapon (not held, not broken, not a static prop) with the
/// shortest walk - not the shortest straight line, which chose things on the floor above or
/// behind a wall - says what and how far to walk, turns you toward the first step of the route
/// (PathGuide, the game's A* graph) and pings the beacon from that route. On reaching it
/// (PickupDistance-like reach, 2.5 m) it is picked up with PTTRPlayer.PickUpWeapon - the same
/// as E with the pickup assist. If someone else takes it first the next nearest is chosen.
/// V again cancels. Pressing V with a weapon already in reach picks it up at once.
/// </summary>
internal static class WeaponSeek
{
    private const float Reach = 2.5f;
    private const float MaxRange = 80f;

    private static Weapon _target;
    private static string _name;
    private static float _nextPing;

    // Choosing: the routes to the closest few by straight line are compared, which takes some frames.
    private sealed class Option { public Weapon Weapon; public float Straight; public Route Route; }
    private const int MaxOptions = 12;
    private const float ChooseTime = 0.4f;
    private static List<Option> _options;
    private static float _chooseBy;
    private static bool _face;      // turn to the route once chosen
    private static string _before;  // said in front of the choice

    // Weapons V gave up on this level (could not get closer for a while: on a shelf, behind a counter).
    private static readonly HashSet<IntPtr> _unreachable = new();
    private static float _closest, _progressAt;
    private const float GiveUpAfter = 8f;
    // Standing under it waiting for you to jump: give that longer before giving up.
    private const float GiveUpUnder = 15f;
    // Pick-up works up to this far above or below (TryTake); jumping raises you, so weapons up
    // to this plus the jump height are worth going for.
    private const float TakeHeight = 2f;
    // Put behind every weapon that has a route.
    private const float NoRoute = 1000f;
    private static float _jump = -1f;
    private static bool _saidJump;

    public static void OnSceneLoaded() { _target = null; _options = null; _unreachable.Clear(); _jump = -1f; }

    /// <summary>How high a jump lifts you: v^2 / 2g from the controller's jump speed and gravity.</summary>
    private static float JumpHeight()
    {
        if (_jump >= 0f) return _jump;
        _jump = 1f;
        var c = UnityEngine.Object.FindObjectOfType<PTTRFirstPersonController>();
        if (c != null)
        {
            var g = Mathf.Abs(Physics.gravity.y) * Mathf.Max(0.1f, c.m_GravityMultiplier);
            if (g > 0.1f && c.m_JumpSpeed > 0f) _jump = Mathf.Clamp(c.m_JumpSpeed * c.m_JumpSpeed / (2f * g), 0f, 3f);
            Log.Info("Seek", $"jump speed {c.m_JumpSpeed} gravity x{c.m_GravityMultiplier} -> jump height {_jump:0.00} m");
        }
        return _jump;
    }

    private static bool High(PTTRPlayer p) => _target.transform.position.y - p.transform.position.y > TakeHeight - 0.3f;

    public static void Toggle()
    {
        if (!Game.InPlay) return;
        if (_target is not null || _options != null) { Stop(); Speech.Say(Strings.SeekOff); return; }
        Scanner.StopBeacon();
        AutoWalk.Stop();
        PathGuide.Reset();
        Choose("", true);
    }

    public static void Stop()
    {
        _target = null;
        _options = null;
        PathGuide.Reset();
    }

    public static void Tick()
    {
        // "is null", not "== null": a destroyed weapon equals null, and must lead to the next one.
        if (_target is null && _options == null) return;
        if (!Game.InPlay) return;
        var p = Game.Player;
        if (p == null) return;
        if (_options != null) { Settle(p); return; }

        // Someone took it or it broke: go for the next nearest instead.
        if (!Free(_target)) { Choose("", false); return; }

        if (TryTake(p)) return;

        var now = Time.unscaledTime;
        // Give up on a weapon you cannot get any closer to, and go for the next one. Measured along
        // the route: walking round a wall can take you further off in a straight line.
        var flatDist = Flat(_target.transform.position - p.transform.position).magnitude;
        // Right under a weapon that is up high: say once to jump for it.
        if (flatDist <= Reach && !_saidJump && High(p)) { _saidJump = true; Speech.Say(Strings.SeekJump); }
        var left = PathGuide.Remaining > 0 ? PathGuide.Remaining : flatDist;
        if (left < _closest - 0.5f) { _closest = left; _progressAt = now; }
        else if (now - _progressAt > (flatDist <= Reach ? GiveUpUnder : GiveUpAfter))
        {
            Log.Info("Seek", $"no progress to '{_target.gameObject.name}' for {GiveUpAfter} s, skipping it");
            _unreachable.Add(_target.Pointer);
            Choose(string.Format(Strings.CantReach, _name) + ". ", false);
            return;
        }
        if (now < _nextPing) return;
        var steer = PathGuide.Steer(p.transform.position, _target.transform.position, AutoWalk.Radius());
        if (!Game.Frame(steer, out var r, out var f, out _)) return;
        var straight = Flat(_target.transform.position - p.transform.position).magnitude;
        var route = PathGuide.Remaining > 0 ? PathGuide.Remaining : straight;
        _nextPing = now + Spatial.PingInterval(route, 20f);
        Cues.Play(Cues.Cue.Beacon, Spatial.Place(r, f, 30f));
    }

    private static bool TryTake(PTTRPlayer p)
    {
        var d = _target.transform.position - p.transform.position;
        if (Mathf.Abs(d.y) > TakeHeight || Flat(d).magnitude > Reach) return false;
        Log.Info("Seek", $"pick up '{_target.gameObject.name}'");
        p.PickUpWeapon(_target);
        Cues.Play2D(Cues.Cue.Arrive);
        Speech.Say(string.Format(Strings.PickedUp, _name));
        Stop();
        return true;
    }

    /// <summary>Turns the player toward the first step of the route (or the weapon itself).</summary>
    private static void Face(PTTRPlayer p)
    {
        var steer = PathGuide.Steer(p.transform.position, _target.transform.position, AutoWalk.Radius());
        var to = Flat(steer - p.transform.position);
        if (to.sqrMagnitude < 0.25f) to = Flat(_target.transform.position - p.transform.position);
        if (to.sqrMagnitude < 0.01f) return;
        Log.Info("Seek", $"turn from {p.transform.position} to {steer}, weapon at {_target.transform.position}");
        p.SetRotation(Quaternion.Euler(0f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0f));
    }

    private static bool Free(Weapon w) =>
        w != null && w.gameObject.activeInHierarchy && !w.held && !w.hasBroken && !w.isStaticNonWeapon &&
        !w.mustBePickedUpByEnemyFirst && // the game's own E refuses those
        !w.isInShop && w.TryCast<BeneathItemPickup>() == null; // for sale, or an item and no weapon

    /// <summary>Starts looking for the weapon with the shortest walk; Settle finishes it.</summary>
    private static void Choose(string before, bool face)
    {
        var p = Game.Player;
        _target = null;
        _options = null;
        PathGuide.Reset();
        if (p == null) return;
        var from = p.transform.position;
        var above = TakeHeight + JumpHeight() - 0.2f;
        var found = new List<Option>();
        foreach (var w in UnityEngine.Object.FindObjectsOfType<Weapon>())
        {
            if (!Free(w)) continue;
            var d = w.transform.position - from;
            // Out of reach even with a jump (high shelves, other floors), or given up on before.
            if (d.y > above || d.y < -1.8f || _unreachable.Contains(w.Pointer)) continue;
            var dist = Flat(d).magnitude;
            if (dist < MaxRange) found.Add(new Option { Weapon = w, Straight = dist });
        }
        if (found.Count == 0) { Speech.Say(before + Strings.NoWeapons); return; }
        found.Sort((a, b) => a.Straight.CompareTo(b.Straight));

        // One in reach is simply taken (the closest may be overhead, out of reach without a jump).
        foreach (var o in found)
        {
            if (o.Straight > Reach) break;
            if (Mathf.Abs(o.Weapon.transform.position.y - from.y) > TakeHeight) continue;
            Target(o.Weapon, o.Straight);
            if (TryTake(p)) return;
        }
        _target = null;

        if (found.Count > MaxOptions) found.RemoveRange(MaxOptions, found.Count - MaxOptions);
        foreach (var o in found) o.Route = Route.Ask(from, o.Weapon.transform.position);
        _options = found;
        _before = before;
        _face = face;
        _chooseBy = Time.unscaledTime + ChooseTime;
    }

    /// <summary>Once the routes are in (or time is up), goes for the shortest.</summary>
    private static void Settle(PTTRPlayer p)
    {
        var late = Time.unscaledTime >= _chooseBy;
        if (!late)
            foreach (var o in _options)
                if (o.Route != null && !o.Route.Done) return;
        var options = _options;
        _options = null;

        Option best = null;
        List<Vector3> route = null;
        var least = float.MaxValue;
        foreach (var o in options)
        {
            if (!Free(o.Weapon)) continue;
            // Sorted by straight line, and no walk is shorter than that.
            if (o.Straight >= least) break;
            var pts = o.Route != null && o.Route.Done ? o.Route.Points() : new List<Vector3>();
            var walk = o.Straight + NoRoute;
            if (pts.Count > 1)
            {
                var gap = o.Weapon.transform.position - pts[^1];
                walk = Mathf.Max(o.Straight, Route.Length(pts) + Flat(gap).magnitude);
                // Under the floor the route ends on (you stand about 1 m above it): no way down to it.
                if (gap.y < 1f - TakeHeight)
                {
                    Log.Info("Seek", $"'{o.Weapon.gameObject.name}' lies {-gap.y:0.0} m under the end of its route, skipping it");
                    _unreachable.Add(o.Weapon.Pointer);
                    continue;
                }
                // Too far from, or too high above, the closest floor you can walk to.
                if (Flat(gap).magnitude > Reach || gap.y > 1f + TakeHeight + JumpHeight()) walk += NoRoute;
            }
            if (walk < least) { least = walk; best = o; route = pts; }
        }
        if (best == null) { Choose(_before, _face); return; }

        var walkable = least < NoRoute;
        var say = walkable ? least : best.Straight;
        Target(best.Weapon, say);
        Log.Info("Seek", $"walk {say:0.0} m, straight {best.Straight:0.0} m, {options.Count} compared, " +
                         $"nearest by straight line '{options[0].Weapon?.gameObject.name}' {options[0].Straight:0.0} m" +
                         (walkable ? "" : ", no route") + (late ? ", out of time" : ""));
        if (route.Count > 1) PathGuide.Use(best.Weapon.transform.position, route);
        if (_face && !Input.GetKey(KeyCode.LeftArrow) && !Input.GetKey(KeyCode.RightArrow)) Face(p);
        Speech.Say(_before + $"{_name}, {Spatial.Distance(say)}" + (High(p) ? ", " + Strings.SeekHigh : ""));
    }

    private static void Target(Weapon w, float dist)
    {
        _target = w;
        _name = TextClean.ThingName(w.gameObject.name);
        _closest = dist;
        _saidJump = false;
        _progressAt = Time.unscaledTime;
        _nextPing = 0f;
        Log.Info("Seek", $"target '{w.gameObject.name}' {dist:0.0} m");
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
