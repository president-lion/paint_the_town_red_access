using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// The last moment before deadly water. When the way you are pushing goes over the edge within
/// half a second, an alarm sounds. With Settings.WaterStop on, your feet also stop at the edge:
/// the movement axes read zero while they point into the water. Jumping over it still works.
/// Only levels with kill zones are checked, and AutoWalk has its own stop.
/// </summary>
internal static class WaterGuard
{
    private const float Lead = 0.5f, MinLook = 0.8f, MaxLook = 3f;
    private const float StopAt = 0.7f;
    private const float Every = 0.25f;

    private static float _forward, _strafe;     // what the player is really pushing
    private static bool _held;
    private static float _nextAlarm;
    private static Vector3 _last;
    private static CharacterController _cc;

    public static void OnSceneLoaded()
    {
        _forward = _strafe = 0f;
        _held = false;
        _cc = null;
    }

    public static void Tick()
    {
        var was = _held;
        _held = false;
        if (!Game.InPlay || AutoWalk.Walking || Game.ModMenuBlocking || !DangerProbe.HasWater) return;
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
        if (dir.sqrMagnitude < 0.04f) return;
        dir.Normalize();

        if (_cc == null) _cc = UnityEngine.Object.FindObjectOfType<PTTRFirstPersonController>()?.GetComponent<CharacterController>();
        if (_cc != null && !_cc.isGrounded) return; // in the air: a jump across is yours to make

        if (Settings.WaterStop) _held = Water(pos, dir, 0.35f) || Water(pos, dir, StopAt);
        if (_held && !was) Log.Info("Danger", $"held at the water, player at {pos}");

        var now = Time.unscaledTime;
        if (!Settings.DangerWarning || now < _nextAlarm) return;
        var speed = Mathf.Min(moved.magnitude / Mathf.Max(0.005f, Time.deltaTime), 10f);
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
