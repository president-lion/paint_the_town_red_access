using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// How far what you are holding reaches, in metres ahead of your eyes. The game has no range
/// number for the player's melee: hits are physical. Each weapon and fist carries VoxelWeapon
/// damage volumes, a line from its transform along its up axis for damageHeight, damageRadius
/// thick (VoxelWeapon.GetSphereExtent, disassembled), and whatever that touches is hit.
///
/// - Held weapon, not swung yet: worked out from the game's own swing. The Swing coroutine turns
///   damage on at pose swing1 and off after swing3, placing the weapon's hand hold on each pose
///   (swingSlice1-3 for a sliceSwing weapon), so the volumes are put through the same poses.
/// - Every real swing: the volumes are followed frame by frame while damage is on (isAttacking)
///   and the farthest point near the middle of the view is the reach. ReachBook keeps these in
///   UserData\PaintTheTownRedAccess\reach.txt, and they replace the estimate.
/// - Fists are animated without poses, so they start from FistsGuess until the first punch.
/// - A gun with ammo reaches as far as its bullet flies (speed x lifetime).
/// Logs "[Reach]".
/// </summary>
internal static class WeaponReach
{
    private const float FistsGuess = 2.05f;     // what the fixed setting used to give
    private const float Middle = 0.45f;         // how far off the centre line still counts as straight ahead
    private const float GunFallback = 40f, GunLongest = 60f;

    private static readonly ReachBook _book = new();
    private static bool _loaded;

    private static IntPtr _held;                // the weapon the values below are for (zero: fists)
    private static bool _haveHeld;
    private static float _estimate = -1f, _nextEstimate, _gunRange = -1f;
    private static string _key = "";

    private static readonly Swing[] _swings = { new(), new() };

    /// <summary>One damage source being followed through a swing.</summary>
    private sealed class Swing
    {
        public IntPtr Weapon;
        public bool Live, CutShort;
        public float Peak, TargetAt;
    }

    private static string FilePath => Path.Combine(Log.Dir, "reach.txt");

    public static void OnSceneLoaded()
    {
        _haveHeld = false;
        foreach (var s in _swings) { s.Live = false; s.Weapon = IntPtr.Zero; }
    }

    /// <summary>Reach of what is in the player's hands now; <paramref name="gun"/> when it would shoot.</summary>
    public static float Current(out bool gun)
    {
        gun = false;
        var wa = Game.Player?.weaponAttack;
        if (wa == null) return FistsGuess;
        Hold(wa);
        var held = wa.currentWeapon;
        if (held != null && Shoots(held.TryCast<WeaponGun>()))
        {
            gun = true;
            return _gunRange;
        }
        var known = _book.Get(_key);
        return Mathf.Max(0.5f, (known > 0f ? known : _estimate > 0f ? _estimate : FistsGuess) + Settings.ReachOffset);
    }

    /// <summary>Every frame: follows the damage volumes while a swing is live.</summary>
    public static void Tick()
    {
        if (!Settings.HitBeep || !Game.InPlay) return;
        var wa = Game.Player.weaponAttack;
        var view = Game.View;
        if (wa == null || view == null) return;
        Hold(wa);
        if (_held != IntPtr.Zero)
        {
            Follow(_swings[0], wa.currentWeapon, wa, view);
            _swings[1].Live = false;
        }
        else
        {
            Follow(_swings[0], wa.armsWeapon, wa, view);   // jab
            Follow(_swings[1], wa.punchWeapon, wa, view);  // punch
        }
    }

    private static void Follow(Swing s, WeaponBase w, WeaponAttack wa, Transform view)
    {
        if (w == null || w.Pointer != s.Weapon) { s.Live = false; s.Weapon = w == null ? IntPtr.Zero : w.Pointer; if (w == null) return; }
        if (w.isAttacking)
        {
            if (!s.Live)
            {
                s.Live = true;
                s.CutShort = false;
                s.Peak = 0f;
                s.TargetAt = HitCheck.TargetDistance(view, 5f);
            }
            s.CutShort |= wa.hitSomething;
            s.Peak = Mathf.Max(s.Peak, Extent(w, view));
            return;
        }
        if (!s.Live) return;
        s.Live = false;

        // A gun in its shooting state is not swung; fists play their whole animation, hit or not.
        var fists = _held == IntPtr.Zero;
        if (!fists && w.IsGun()) return;
        var before = Current(out _) - Settings.ReachOffset;
        var changed = _book.Add(_key, s.Peak, s.CutShort && !fists, before);
        Log.Debug("Reach", $"{_key}: swung {s.Peak:0.00} m{(s.CutShort ? ", hit something" : "")}, using {before:0.00}" +
                           (s.TargetAt < 100f ? $", target was at {s.TargetAt:0.00}" : ""));
        if (!changed) return;
        Log.Info("Reach", $"{_key}: reach {before:0.00} -> {_book.Get(_key):0.00} m");
        try { File.WriteAllText(FilePath, _book.Save()); } catch (Exception ex) { Log.Once("Reach.save", ex); }
    }

    /// <summary>Notices a change of weapon and works out its values once.</summary>
    private static void Hold(WeaponAttack wa)
    {
        if (!_loaded)
        {
            _loaded = true;
            try { if (File.Exists(FilePath)) _book.Load(File.ReadAllText(FilePath)); } catch (Exception ex) { Log.Once("Reach.load", ex); }
        }
        var w = wa.currentWeapon;
        var ptr = w == null ? IntPtr.Zero : w.Pointer;
        var now = Time.unscaledTime;
        if (!_haveHeld || ptr != _held)
        {
            _haveHeld = true;
            _held = ptr;
            _key = w == null ? "fists" : ReachBook.Key(w.gameObject.name);
            _estimate = -1f;
            _gunRange = GunFallback;
            _nextEstimate = now + 0.2f; // let the pick-up put it in the hand first
            if (w != null) _gunRange = GunRange(w.TryCast<WeaponGun>());
            return;
        }
        if (w == null || _estimate > 0f || now < _nextEstimate || _book.Get(_key) > 0f) return;
        _nextEstimate = now + 1f;
        _estimate = Estimate(w, wa, Game.View);
        Log.Info("Reach", $"{_key}: worked out {_estimate:0.00} m from its swing");
    }

    // ---- geometry ----------------------------------------------------------------------------

    /// <summary>Farthest the damage volumes reach ahead of the eyes right now, near the middle of the view.</summary>
    private static float Extent(WeaponBase w, Transform view)
    {
        var best = 0f;
        foreach (var (point, radius) in Volumes(w))
            best = Mathf.Max(best, Ahead(point - view.position, view, radius));
        return best;
    }

    private static float Ahead(Vector3 offset, Transform view, float radius)
    {
        if (Mathf.Abs(Vector3.Dot(offset, view.right)) > Middle + radius) return 0f;
        var up = Vector3.Dot(offset, view.up);
        if (up < -1.4f || up > 0.6f) return 0f;
        return Vector3.Dot(offset, view.forward) + radius;
    }

    /// <summary>Points along every damage volume of a weapon, in the world, with their radius.</summary>
    private static List<(Vector3 Point, float Radius)> Volumes(WeaponBase w)
    {
        var list = new List<(Vector3, float)>();
        var parts = w.voxelWeapons;
        if (parts == null) return list;
        foreach (var v in parts)
        {
            if (v == null || !v.gameObject.activeInHierarchy) continue;
            var t = v.transform;
            list.Add((t.position, v.damageRadius));
            if (v.usePointLineTest || v.damageHeight <= 0f) continue; // a single point
            list.Add((t.position + t.up * (v.damageHeight * 0.5f), v.damageRadius));
            list.Add((t.position + t.up * v.damageHeight, v.damageRadius));
        }
        return list;
    }

    /// <summary>The reach of a held weapon's swing from the game's own swing poses, -1 if it cannot be worked out.</summary>
    private static float Estimate(Weapon w, WeaponAttack wa, Transform view)
    {
        if (view == null) return -1f;
        var hand = w.useHandHold != null ? w.useHandHold : w.handHold;
        if (hand == null) return -1f;
        var poses = w.sliceSwing ? new[] { wa.swingSlice1, wa.swingSlice2, wa.swingSlice3 }
                                 : new[] { wa.swing1, wa.swing2, wa.swing3 };
        foreach (var p in poses) if (p == null) return -1f;
        var volumes = Volumes(w);
        var toHand = Quaternion.Inverse(hand.rotation);
        var best = -1f;
        for (var leg = 0; leg < 2; leg++)
            for (var step = 0; step <= 8; step++)
            {
                var at = step / 8f;
                var pos = Vector3.Lerp(poses[leg].position, poses[leg + 1].position, at);
                var rot = Quaternion.Slerp(poses[leg].rotation, poses[leg + 1].rotation, at);
                foreach (var (point, radius) in volumes)
                    best = Mathf.Max(best, Ahead(pos + rot * (toHand * (point - hand.position)) - view.position, view, radius));
            }
        return best < ReachBook.Shortest || best > ReachBook.Longest ? -1f : best;
    }

    // ---- guns --------------------------------------------------------------------------------

    private static bool Shoots(WeaponGun gun) => gun != null && gun.IsGun() && (gun.unlimitedAmmo || gun.ammo > 0);

    private static float GunRange(WeaponGun gun)
    {
        if (gun == null) return GunFallback;
        var b = gun.bullet != null ? gun.bullet.GetComponent<Bullet>() : null;
        var range = b != null ? b.speed * b.lifetime : 0f;
        Log.Info("Reach", $"{_key}: gun, ammo {gun.ammo}, bullet {(b != null ? $"{b.speed:0.#} m/s for {b.lifetime:0.##} s" : "unknown")}");
        return range > 0.5f ? Mathf.Min(range, GunLongest) : GunFallback;
    }
}
