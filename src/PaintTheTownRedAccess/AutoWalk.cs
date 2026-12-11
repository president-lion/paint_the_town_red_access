using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// Shift+Home: walk by itself to the thing the scanner has selected (enemy, weapon, door,
/// exit...), along the game's A* route (PathGuide), the way the beacon leads.
///
/// Driving: each frame it turns the player toward the route's steer point
/// (PTTRPlayer.SetRotation, as Z does) and sets the MoveForward / Strafe axes:
/// PTTRFirstPersonController.GetInput reads InputSystem.GetAxis for movement as real calls, and
/// Update reads Jump as InputSystem.GetButtonDown(11) (both disassembled), so postfixes there
/// move the player exactly like the keys. It walks only while roughly facing the steer point.
///
/// Not getting stuck:
/// - The steer point must be visible to a body-wide capsule at knee and chest height
///   (PathGuide clearance), so it does not cut corners into door frames and table edges.
/// - Wall slide: when something solid is just ahead it sidesteps toward the more open side
///   while walking on.
/// - Blocked: pushing forward but moving under 12 cm in 0.3 s, twice running, starts a
///   recovery: jump plus sidestep, or back off and sidestep the other way, then a fresh route.
///   Swing doors are physics bodies that walking pushes open, so they are never walls here; a
///   door that swings back into you is handled by backing off.
/// - It gives up (and says how far it still is) after 6 recoveries without progress or 20 s
///   without getting 0.5 m closer along the route.
/// - It stops before deadly water or a big drop (DangerProbe.Ahead).
/// Any movement or turn key, Shift+Home again, V or the beacon stops it. On arrival (1.5 m) it
/// faces the thing and chimes. Logs "[Walk]".
/// </summary>
internal static class AutoWalk
{
    private const int MoveForward = 0, Strafe = 1, Jump = 11;
    private const float ArriveDistance = 1.5f;
    private const float TurnRate = 300f;     // degrees per second
    private const float WalkCone = 35f;      // walk only when the steer point is this close to straight ahead
    private const float GiveUpAfter = 20f;   // seconds without getting closer along the route
    private const int MaxRecoveries = 6;
    private const float SampleEvery = 0.3f;
    private const float MinMove = 0.12f;     // metres per sample that count as moving
    private const float SlideLook = 0.7f;    // wall-slide probe length ahead
    private const float KneeHeight = 0.65f, ChestHeight = 1.2f;

    private enum Mode { Walk, Back, Side }

    private static Transform _target;
    private static string _name;
    private static float _forward, _strafe;
    private static float _best, _progressAt, _nextPing;
    private static Mode _mode;
    private static float _modeUntil;
    private static float _side;              // +1 right, -1 left
    private static int _recoveries;
    private static Vector3 _samplePos;
    private static float _sampleAt;
    private static bool _pushed;             // walking forward during the current sample
    private static int _blockedSamples;
    private static int _jumpFrom = -1;
    private static float _radius = -1f;

    public static bool Walking => _target != null;

    private static readonly KeyCode[] CancelKeys =
    {
        KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D,
        KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
    };

    public static void OnSceneLoaded() { _target = null; _radius = -1f; }

    public static void Toggle()
    {
        if (!Game.InPlay) return;
        if (_target != null) { Stop(); Speech.Say(Strings.WalkOff); return; }
        var sel = Scanner.Selected;
        if (sel == null) { Speech.Say(Strings.NothingSelected); return; }
        if (!sel.gameObject.activeInHierarchy) { Speech.Say(string.Format(Strings.Gone, Scanner.SelectedName)); return; }
        var p = Game.Player;
        if (p == null) return;

        Scanner.StopBeacon();
        WeaponSeek.Stop();
        PathGuide.Reset();
        _target = sel;
        _name = Scanner.SelectedName;
        _best = float.MaxValue;
        _progressAt = Time.unscaledTime;
        _nextPing = 0f;
        _mode = Mode.Walk;
        _recoveries = 0;
        _side = 1f;
        _samplePos = p.transform.position;
        _sampleAt = Time.time;
        _blockedSamples = 0;
        var d = Flat(sel.position - p.transform.position).magnitude;
        Log.Info("Walk", $"to '{sel.gameObject.name}' {d:0.0} m, body radius {Radius():0.00}");
        Speech.Say(string.Format(Strings.WalkingTo, _name, Spatial.Distance(d)));
    }

    public static void Stop()
    {
        if (_target == null) return;
        _target = null;
        _forward = _strafe = 0f;
        PathGuide.Reset();
    }

    public static void Tick()
    {
        _forward = _strafe = 0f;
        if (_target == null) return;
        if (!Game.InPlay) { Stop(); return; }
        foreach (var k in CancelKeys)
            if (Input.GetKeyDown(k)) { Log.Info("Walk", $"cancelled by {k}"); Stop(); Speech.Say(Strings.WalkOff); return; }
        if (_target == null || !_target.gameObject.activeInHierarchy)
        {
            var gone = _name;
            Stop();
            Speech.Say(string.Format(Strings.Gone, gone));
            return;
        }
        var p = Game.Player;
        var view = Game.View;
        if (p == null || view == null) return;
        var now = Time.unscaledTime;
        if (!PTTRPlayer.CanControl) { _progressAt = now; _sampleAt = Time.time; _samplePos = p.transform.position; return; }

        var from = p.transform.position;
        var straight = Flat(_target.position - from).magnitude;
        if (straight < ArriveDistance)
        {
            Face(p, view, _target.position, 1000f);
            var name = _name;
            Log.Info("Walk", $"arrived at '{_target.gameObject.name}'");
            Stop();
            Cues.Play2D(Cues.Cue.Arrive);
            Speech.Say(string.Format(Strings.Arrived, name));
            return;
        }

        var steer = PathGuide.Steer(from, _target.position, Radius());
        var route = PathGuide.Remaining > 0 ? PathGuide.Remaining : straight;
        if (route < _best - 0.5f) { _best = route; _progressAt = now; _recoveries = 0; }
        else if (now - _progressAt > GiveUpAfter) { GiveUp($"no progress for {GiveUpAfter} s", route, straight); return; }

        var aim = Flat(steer - from).sqrMagnitude < 0.25f ? _target.position : steer;
        var off = Face(p, view, aim, TurnRate * Time.deltaTime);
        var fwd = Flat(view.forward).normalized;
        var right = new Vector3(fwd.z, 0f, -fwd.x);

        switch (_mode)
        {
            case Mode.Back:
                _forward = -1f;
                _strafe = _side * 0.5f;
                if (Time.time >= _modeUntil) { _mode = Mode.Side; _modeUntil = Time.time + 0.6f; }
                break;
            case Mode.Side:
                _forward = 0.6f;
                _strafe = _side;
                if (Time.time >= _modeUntil) { _mode = Mode.Walk; PathGuide.Reset(); }
                break;
            default:
                if (Mathf.Abs(off) <= WalkCone)
                {
                    _forward = 1f;
                    // Wall slide: something solid right ahead, ease off toward the open side.
                    if (Blocked(from, fwd, SlideLook)) _strafe = OpenSide(from, fwd, right) * 0.8f;
                }
                break;
        }

        // Never walk into deadly water or off a ledge.
        var moveDir = (fwd * _forward + right * _strafe);
        if (moveDir.sqrMagnitude > 0.01f)
        {
            moveDir.Normalize();
            var danger = DangerProbe.Ahead(from, moveDir, 0.9f) ?? DangerProbe.Ahead(from, moveDir, 1.6f);
            if (danger != null)
            {
                Log.Info("Walk", $"stopped: {danger} ahead, {route:0.0} m from '{_target.gameObject.name}'");
                Stop();
                Speech.Say(danger == "water" ? Strings.WalkWater : Strings.WalkDrop);
                return;
            }
        }

        CheckBlocked(p, route, straight);
        if (_target == null) return;

        if (now >= _nextPing && Game.Frame(steer, out var r, out var f, out _))
        {
            _nextPing = now + Spatial.PingInterval(route, 30f);
            Cues.Play(Cues.Cue.Beacon, Spatial.Place(r, f, 40f));
        }
    }

    /// <summary>Samples real movement: pushing forward yet hardly moving, twice running, starts a recovery.</summary>
    private static void CheckBlocked(PTTRPlayer p, float route, float straight)
    {
        if (_mode == Mode.Walk && _forward > 0f) _pushed = true;
        if (Time.time - _sampleAt < SampleEvery) return;
        var pos = p.transform.position;
        var moved = Flat(pos - _samplePos).magnitude;
        _samplePos = pos;
        _sampleAt = Time.time;
        var pushed = _pushed;
        _pushed = false;
        if (!pushed || _mode != Mode.Walk || moved >= MinMove) { _blockedSamples = 0; return; }
        if (++_blockedSamples < 2) return;
        _blockedSamples = 0;

        if (++_recoveries > MaxRecoveries) { GiveUp($"{MaxRecoveries} recoveries failed", route, straight); return; }
        var view = Game.View;
        var fwd = Flat(view.forward).normalized;
        var right = new Vector3(fwd.z, 0f, -fwd.x);
        var open = OpenSide(p.transform.position, fwd, right);
        Cues.Play2D(Cues.Cue.Bump);
        if (_recoveries % 2 == 1)
        {
            // Low obstacle or a corner: hop and step round it.
            _side = open;
            _jumpFrom = Time.frameCount;
            _mode = Mode.Side;
            _modeUntil = Time.time + 0.6f;
            Log.Info("Walk", $"blocked, recovery {_recoveries}: jump and step {(_side > 0 ? "right" : "left")}");
        }
        else
        {
            // Still stuck: back off and go round the other way (or the open way, if clearly better).
            _side = -_side;
            if (Mathf.Abs(Free(p.transform.position, right * open, 3f) - Free(p.transform.position, -right * open, 3f)) > 1f) _side = open;
            _mode = Mode.Back;
            _modeUntil = Time.time + 0.5f;
            Log.Info("Walk", $"blocked, recovery {_recoveries}: back off and step {(_side > 0 ? "right" : "left")}");
        }
        PathGuide.Reset();
    }

    private static void GiveUp(string why, float route, float straight)
    {
        Log.Info("Walk", $"gave up ({why}) {route:0.0} m along the route from '{_target.gameObject.name}'");
        var name = _name;
        Stop();
        Cues.Play2D(Cues.Cue.Bump);
        Speech.Say(string.Format(Strings.WalkStuck, name, Spatial.Distance(straight)));
    }

    /// <summary>+1 if there is more room to the right (ahead-right and right), -1 if to the left.</summary>
    private static float OpenSide(Vector3 feet, Vector3 fwd, Vector3 right)
    {
        var r = Free(feet, (fwd + right).normalized, 3f) + Free(feet, right, 3f);
        var l = Free(feet, (fwd - right).normalized, 3f) + Free(feet, -right, 3f);
        return r >= l ? 1f : -1f;
    }

    private static bool Blocked(Vector3 feet, Vector3 dir, float dist) => Free(feet, dir, dist) < dist;

    /// <summary>Free distance along <paramref name="dir"/> for the body, the nearer of knee and chest height.</summary>
    private static float Free(Vector3 feet, Vector3 dir, float max)
    {
        var rad = Radius() * 0.9f;
        return Mathf.Min(Cast(feet + Vector3.up * KneeHeight, dir, max, rad),
                         Cast(feet + Vector3.up * ChestHeight, dir, max, rad));
    }

    private static float Cast(Vector3 from, Vector3 dir, float max, float radius)
    {
        var hits = Physics.SphereCastAll(from, radius, dir, max, ~0, QueryTriggerInteraction.Ignore);
        var best = max;
        if (hits == null) return best;
        foreach (var h in hits)
        {
            if (h.distance <= 0f) continue; // touching at the start
            if (DangerProbe.IsSolid(h.collider) && h.distance < best) best = h.distance;
        }
        return best;
    }

    /// <summary>The player's CharacterController radius (capped), 0.35 m if it cannot be read.</summary>
    private static float Radius()
    {
        if (_radius > 0f) return _radius;
        _radius = 0.35f;
        var c = UnityEngine.Object.FindObjectOfType<PTTRFirstPersonController>();
        var cc = c != null ? c.GetComponent<CharacterController>() : null;
        if (cc != null) _radius = Mathf.Clamp(cc.radius, 0.2f, 0.45f);
        return _radius;
    }

    /// <summary>Turns the view toward <paramref name="point"/> by at most <paramref name="maxStep"/>
    /// degrees; returns how far off it still was before turning (signed degrees).</summary>
    private static float Face(PTTRPlayer p, Transform view, Vector3 point, float maxStep)
    {
        var to = Flat(point - p.transform.position);
        if (to.sqrMagnitude < 0.01f) return 0f;
        var want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        var have = view.eulerAngles.y;
        var off = Mathf.DeltaAngle(have, want);
        if (Mathf.Abs(off) > 1f)
            p.SetRotation(Quaternion.Euler(0f, have + Mathf.Clamp(off, -maxStep, maxStep), 0f));
        return off;
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    [HarmonyPatch(typeof(InputSystem), nameof(InputSystem.GetAxis))]
    private static class Axis
    {
        private static bool _logged;

        private static void Postfix(int actionID, ref float __result)
        {
            if (_target == null || ButtonMenu.BlockingInput) return;
            if (actionID == MoveForward)
            {
                __result = _forward;
                if (!_logged && _forward > 0f) { _logged = true; Log.Info("Walk", "forward axis patched"); }
            }
            else if (actionID == Strafe) __result = _strafe;
        }
    }

    /// <summary>Jump for this frame and the next (whichever the controller's Update reads after the mod's tick).</summary>
    [HarmonyPatch(typeof(InputSystem), nameof(InputSystem.GetButtonDown))]
    private static class JumpPress
    {
        private static void Postfix(int actionID, ref bool __result)
        {
            if (actionID != Jump || _target == null || _jumpFrom < 0) return;
            var f = Time.frameCount;
            if (f > _jumpFrom + 1) { _jumpFrom = -1; return; }
            if (f >= _jumpFrom) __result = true;
        }
    }
}
