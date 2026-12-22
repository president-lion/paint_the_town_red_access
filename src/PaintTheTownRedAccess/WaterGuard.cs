using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// The last moment before deadly water. When the way you are pushing goes over the edge within
/// half a second, an alarm sounds. With Settings.WaterStop on, your feet also stop at the edge
/// (the movement axes read zero while they point into the water, in the air too), and Space does
/// nothing while a jump from here would come down in it.
/// Only levels with kill zones are checked, and AutoWalk has its own stop.
/// </summary>
internal static class WaterGuard
{
    private const float Lead = 0.5f, MinLook = 0.8f, MaxLook = 3f;
    private const float StopAt = 0.7f;
    private const float StopLead = 0.3f;   // seconds of running to stop in
    // Jump speed 8 and gravity x2 (19.6) give 0.82 s back to the same height; water lies lower, so a little more.
    private const float AirTime = 0.95f;
    private const float Every = 0.25f;

    private static float _forward, _strafe;     // what the player is really pushing
    private static bool _held, _noJump, _noJumpWas;
    private static float _nextJumpLog, _nextJumpCheck;
    private static float _nextAlarm;
    private static Vector3 _last;
    private static CharacterController _cc;

    public static void OnSceneLoaded()
    {
        _forward = _strafe = 0f;
        _held = _noJump = _noJumpWas = false;
        _cc = null;
    }

    public static void Tick()
    {
        var was = _held;
        _held = false;
        if (!Settings.WaterStop) _noJump = false;
        if (!Game.InPlay || AutoWalk.Walking || Game.ModMenuBlocking || !DangerProbe.HasWater) { _noJump = false; return; }
        var view = Game.View;
        if (view == null) return;
        var pos = Game.Player.transform.position;
        var moved = pos - _last;
        _last = pos;
        moved.y = 0f;

        var fwd = view.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-4f) return;
        fwd.Normalize();
        var dir = fwd * _forward + new Vector3(fwd.z, 0f, -fwd.x) * _strafe;
        if (dir.sqrMagnitude < 0.04f) { _noJump = false; return; }
        dir.Normalize();

        var velocity = moved / Mathf.Max(0.005f, Time.deltaTime);
        var speed = Mathf.Min(velocity.magnitude, 10f);
        if (_cc == null) _cc = UnityEngine.Object.FindObjectOfType<PTTRFirstPersonController>()?.GetComponent<CharacterController>();
        var grounded = _cc == null || _cc.isGrounded;

        if (Settings.WaterStop)
        {
            // Stop sooner when running; in the air too, so steering can't carry you over the edge.
            var stopAt = Mathf.Max(StopAt, speed * StopLead);
            _held = Water(pos, dir, 0.35f) || Water(pos, dir, stopAt);
            if (grounded && Time.unscaledTime >= _nextJumpCheck)
            {
                _nextJumpCheck = Time.unscaledTime + 0.1f;
                _noJump = JumpLandsInWater(pos, velocity, speed, dir);
            }
            if (_noJump && !_noJumpWas) Log.Info("Danger", $"jump would land in the water, player at {pos}, speed {speed:F1}");
            _noJumpWas = _noJump;
        }
        if (_held && !was) Log.Info("Danger", $"held at the water, player at {pos}");
        if (!grounded) return; // the alarm is for walking; a jump is already decided

        var now = Time.unscaledTime;
        if (!Settings.DangerWarning || now < _nextAlarm) return;
        var look = Mathf.Clamp(speed * Lead, MinLook, MaxLook);
        for (var at = 0.4f; at <= look; at += 0.4f)
        {
            if (!Water(pos, dir, at)) continue;
            _nextAlarm = now + Every;
            var right = Vector3.Dot(dir, new Vector3(fwd.z, 0f, -fwd.x));
            Cues.Play(Cues.Cue.Edge, new Placement(right * 0.7f, 1f, 1f));
            break;
        }
    }

    private static bool Water(Vector3 pos, Vector3 dir, float at) => DangerProbe.Ahead(pos, dir, at) == "water";

    /// <summary>
    /// Where a jump from here comes down: the run-up carries you speed x airtime along the way you are
    /// moving (standing still, the way you push, as the controller steers in the air). Water anywhere
    /// from just ahead to a little past that point means the jump would end in it.
    /// </summary>
    private static bool JumpLandsInWater(Vector3 pos, Vector3 velocity, float speed, Vector3 push)
    {
        var way = speed > 0.5f ? velocity.normalized : push;
        var land = speed * AirTime;
        for (var at = 0.35f; at <= land + 1.2f; at += 0.4f)
            if (Water(pos, way, at)) return true;
        return false;
    }

    /// <summary>Space does nothing while the jump would land in deadly water (WaterStop).</summary>
    [HarmonyPatch(typeof(InputSystem), nameof(InputSystem.GetButtonDown))]
    private static class JumpBlock
    {
        private static void Postfix(int actionID, ref bool __result)
        {
            if (actionID != AutoWalk.Jump || !__result || !_noJump || !Settings.WaterStop) return;
            __result = false;
            if (Time.unscaledTime >= _nextJumpLog)
            {
                _nextJumpLog = Time.unscaledTime + 1f;
                Log.Info("Danger", "jump stopped at the water");
                Cues.Play(Cues.Cue.Edge, new Placement(0f, 1f, 1f));
            }
        }
    }

    [HarmonyPatch(typeof(InputSystem), nameof(InputSystem.GetAxis))]
    private static class Axis
    {
        private static void Postfix(int actionID, ref float __result)
        {
            if (actionID == AutoWalk.MoveForward) _forward = __result;
            else if (actionID == AutoWalk.Strafe) _strafe = __result;
            else return;
            if (_held) __result = 0f;
        }
    }
}
