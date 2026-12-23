using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// A thud when you walk into something. While a movement key is held (W/S/Up/Down to walk,
/// A/D to strafe - Left/Right only turn) and the player barely moves (under 0.4 m/s for a
/// quarter of a second), the Bump cue plays from the side you are pushing toward, every
/// half second until you move again or let go. When a person stands in the way it is pitched up.
/// </summary>
internal static class WallBump
{
    private const float MinSpeed = 0.4f;
    private const float BlockedFor = 0.25f;
    private const float Repeat = 0.5f;
    private const float PersonReach = 1.4f, PersonPitch = 1.7f;

    private static Vector3 _lastPos;
    private static bool _havePos;
    private static float _blocked, _nextBump;
    private static int _logged;

    public static void OnSceneLoaded() { _havePos = false; _blocked = 0f; _logged = 0; }

    public static void Tick()
    {
        if (!Game.InPlay || ButtonMenu.BlockingInput) { _havePos = false; return; }
        var p = Game.Player;
        var pos = p.transform.position;
        var dt = Time.deltaTime;
        var moved = _havePos ? new Vector2(pos.x - _lastPos.x, pos.z - _lastPos.z).magnitude : float.MaxValue;
        _lastPos = pos;
        _havePos = true;
        if (dt <= 0f) return;

        float forward = 0f, right = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) forward += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) forward -= 1f;
        if (Input.GetKey(KeyCode.D)) right += 1f;
        if (Input.GetKey(KeyCode.A)) right -= 1f;
        if (forward == 0f && right == 0f) { _blocked = 0f; return; }

        _blocked = moved / dt < MinSpeed ? _blocked + dt : 0f;
        if (_blocked < BlockedFor) return;
        var now = Time.unscaledTime;
        if (now < _nextBump) return;
        _nextBump = now + Repeat;
        var place = Spatial.Place(right, forward, 0f);
        var who = PersonInTheWay(p, pos, forward, right);
        // A person in the way: the same thud pitched up, so a crowd is not taken for a wall.
        Cues.Play(Cues.Cue.Bump, who == null ? place : new Placement(place.Pan, place.Volume, PersonPitch));
        if (_logged++ < 20) Log.Info("Bump", $"blocked at {pos} pushing {(forward > 0 ? "forward" : forward < 0 ? "back" : "")}{(right > 0 ? " right" : right < 0 ? " left" : "")}{(who != null ? ", by " + who : "")}");
    }

    /// <summary>The name of a living person within reach in the way you push, or null.</summary>
    private static string PersonInTheWay(PTTRPlayer p, Vector3 pos, float forward, float right)
    {
        var fwd = Game.View != null ? Game.View.forward : p.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-4f) return null;
        fwd.Normalize();
        var dir = fwd * forward + new Vector3(fwd.z, 0f, -fwd.x) * right;
        dir.y = 0f;
        if (dir.sqrMagnitude < 1e-4f || CharacterManager.enemies is not { } enemies) return null;
        dir.Normalize();
        for (var i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e == null || !e.isActiveAndEnabled || e.IsDead()) continue;
            var to = e.transform.position - pos;
            if (Mathf.Abs(to.y) > 1.5f) continue;
            to.y = 0f;
            var d = to.magnitude;
            if (d < PersonReach && (d < 0.3f || Vector3.Dot(to / d, dir) > 0.5f)) return e.gameObject.name;
        }
        return null;
    }
}
