using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// Which way you face, against directions that stay put when you turn. North is the level's +Z,
/// so yaw 0; most levels are built square to it.
///   T        "north east, 47 degrees, main room" (Places)
///   Shift+T  turns you square to the nearest of north, east, south and west
/// While an arrow key turns you, a tick marks each of the eight compass points you pass: highest
/// for north, lowest for south, softer for the in-between ones. Settings.CompassTicks.
/// </summary>
internal static class Compass
{
    private const float SnapRate = 700f;    // faster than any key turn: Z, V, K or a respawn

    private static float _yaw;
    private static bool _have;

    public static void Say()
    {
        var view = Game.View;
        if (view == null) return;
        var here = Places.Here();
        Speech.Say(Spatial.Compass(view.eulerAngles.y) + (here == null ? "" : ", " + here));
    }

    public static void Square()
    {
        var p = Game.Player;
        var view = Game.View;
        if (p == null || view == null) return;
        var yaw = Mathf.Round(view.eulerAngles.y / 90f) * 90f % 360f;
        p.SetRotation(Quaternion.Euler(0f, yaw, 0f));
        Speech.Say(Spatial.CompassPoint(yaw));
    }

    public static void Tick()
    {
        var view = Game.InPlay ? Game.View : null;
        if (view == null) { _have = false; return; }
        var yaw = view.eulerAngles.y;
        var from = _yaw;
        var had = _have;
        _yaw = yaw;
        _have = true;
        if (!had || !Settings.CompassTicks || !Settings.ArrowTurning || Game.ModMenuBlocking || AutoWalk.Walking) return;
        if (!Input.GetKey(KeyCode.LeftArrow) && !Input.GetKey(KeyCode.RightArrow)) return;
        if (Mathf.Abs(Mathf.DeltaAngle(from, yaw)) > SnapRate * Mathf.Max(0.005f, Time.unscaledDeltaTime)) return;
        var point = Spatial.Crossed(from, yaw);
        if (point < 0) return;
        var pitch = point == 0 ? 1.5f : point == 4 ? 0.7f : 1f;
        Cues.Play(Cues.Cue.Compass, new Placement(0f, point % 2 == 0 ? 0.6f : 0.25f, pitch));
    }
}
