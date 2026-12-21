using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// E without aiming. The game's E (WeaponAttack.InteractWithWeaponOrButton) only takes what a
/// ray and sphere casts straight out of the camera hit - a weapon or a WorldButton - so you
/// must face it, and look down for things on the floor. After E, if the game neither picked
/// up a weapon nor pressed the nearest button, this does whichever of the two is nearer
/// within reach and in sight (PTTRPlayer.PickUpWeapon / WorldButton.PressButton) and says what it did.
/// </summary>
internal static class PickupAssist
{
    private const float Reach = 2.5f;
    private const float CheckDelay = 0.2f;

    private static float _checkAt = -1f;
    private static IntPtr _heldBefore;
    private static WorldButton _buttonBefore;
    private static bool _buttonWasPressed;
    private static float _buttonT;

    public static void Tick()
    {
        if (!Settings.PickupAssist || !Game.InPlay || ButtonMenu.BlockingInput) { _checkAt = -1f; return; }
        var p = Game.Player;
        var from = p.transform.position;
        var now = Time.unscaledTime;

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (BeneathSpots.Here)
            {
                // The game is offering something for E and will do it itself.
                if (BeneathWatch.PromptShowing) { _checkAt = -1f; BeneathWatch.PressedOnPrompt(); return; }
                if (BeneathWatch.FaceStation()) { _checkAt = -1f; return; }
            }
            _heldBefore = Held(p);
            _buttonBefore = NearestButton(from, out _);
            _buttonWasPressed = _buttonBefore != null && _buttonBefore.pressed;
            _buttonT = _buttonBefore != null ? _buttonBefore.pressChangeT : 0f;
            _checkAt = now + CheckDelay;
            return;
        }

        if (_checkAt < 0f || now < _checkAt) return;
        _checkAt = -1f;
        if (Held(p) != _heldBefore) return; // the game picked something up
        // The game pressed it: pressed flipped, or its press animation moved (a one-shot button
        // can finish and flip back within the check delay, so pressed alone is not enough).
        if (_buttonBefore != null &&
            (_buttonBefore.pressed != _buttonWasPressed || Mathf.Abs(_buttonBefore.pressChangeT - _buttonT) > 0.001f)) return;

        var weapon = NearestWeapon(from, out var weaponDist);
        var button = NearestButton(from, out var buttonDist);
        if (button != null && (weapon == null || buttonDist <= weaponDist))
        {
            Log.Info("Pickup", $"assist: press '{button.gameObject.name}' at {buttonDist:0.0}m");
            if (BeneathSpots.CaseName(button, out _) is { } sale) { Buy(button, sale); return; }
            button.PressButton();
            Speech.Say(string.Format(Strings.Pressed, Scanner.ButtonName(button)));
            return;
        }
        if (weapon == null) { Speech.Say(Strings.NothingInReach); return; }
        var name = TextClean.ThingName(weapon.gameObject.name);
        Log.Info("Pickup", $"assist: '{weapon.gameObject.name}' at {weaponDist:0.0}m");
        if (BeneathSpots.Here) { TakeBeneath(p, weapon); return; }
        p.PickUpWeapon(weapon);
        Speech.Say(string.Format(Strings.PickedUp, name));
    }

    private static void Buy(WorldButton button, string sale)
    {
        if (BeneathText.Cost(button.interactUIText, Beneath.GoldColourHex) > Beneath.Gold)
        {
            button.PressButton(); // the game's own refusal sound
            BeneathWatch.SayTooDear();
            return;
        }
        BeneathWatch.Buying();
        button.PressButton();
        Speech.Say(string.Format(Strings.Pressed, sale));
    }

    /// <summary>
    /// The same steps as the game's E (InteractWithWeaponOrButton, decompiled): a shop weapon is paid for
    /// first - PickUpWeapon alone would hand it over for nothing - and an item goes to the player's items
    /// instead of the hand.
    /// </summary>
    private static void TakeBeneath(PTTRPlayer p, Weapon weapon)
    {
        var item = weapon.TryCast<BeneathItemPickup>();
        var name = item != null ? BeneathSpots.ItemName(item.item) : null;
        name ??= TextClean.ThingName(weapon.gameObject.name);
        var forSale = weapon.isInShop;
        if (forSale)
        {
            BeneathWatch.Buying();
            if (!(item != null ? Beneath.BuyItem(item.item) : Beneath.BuyWeapon(weapon))) { BeneathWatch.SayTooDear(); return; }
        }
        if (item != null)
        {
            p.AddItemFromInfo(Beneath.GetItemInfo(item.item));
            item.DestroyItem();
        }
        else p.PickUpWeapon(weapon);
        Speech.Say(string.Format(forSale ? Strings.BnBought : Strings.PickedUp, name));
    }

    private static IntPtr Held(PTTRPlayer p)
    {
        var w = p.CurrentWeapon();
        return w == null ? IntPtr.Zero : w.Pointer;
    }

    /// <summary>Ground distance within reach and within 2 m of height, else float.MaxValue.</summary>
    private static float Dist(Vector3 from, Vector3 to)
    {
        var d = to - from;
        if (Mathf.Abs(d.y) > 2f) return float.MaxValue;
        d.y = 0f;
        var dist = d.magnitude;
        return dist <= Reach ? dist : float.MaxValue;
    }

    /// <summary>
    /// No wall, counter front or floor between the eyes and the thing: the game's E is a ray from
    /// the camera, so the assist must not reach through solid level geometry either. Loose props,
    /// people and anything within 0.3 m of the thing itself (the shelf it sits on) do not block.
    /// </summary>
    private static bool InSight(Transform t)
    {
        var view = Game.View;
        if (view == null) return true;
        var eye = view.position;
        var d = t.position - eye;
        var len = d.magnitude;
        if (len < 0.05f) return true;
        var hits = Physics.RaycastAll(eye, d / len, len, DangerProbe.SolidMask, QueryTriggerInteraction.Ignore);
        if (hits == null) return true;
        foreach (var h in hits)
        {
            if (h.distance > len - 0.3f) continue;
            var c = h.collider;
            if (c == null || c.transform.IsChildOf(t)) continue;
            if (DangerProbe.IsSolid(c)) return false;
        }
        return true;
    }

    private static Weapon NearestWeapon(Vector3 from, out float best)
    {
        Weapon found = null;
        best = float.MaxValue;
        foreach (var w in UnityEngine.Object.FindObjectsOfType<Weapon>())
        {
            // mustBePickedUpByEnemyFirst: the game's own E refuses these too (InteractWithWeaponOrButton).
            if (w == null || w.held || w.isStaticNonWeapon || w.mustBePickedUpByEnemyFirst || w.hasBroken || !w.gameObject.activeInHierarchy) continue;
            // An item in a display case is bought by pressing the case.
            if (w.TryCast<BeneathItemPickup>() is { } item && item.displayCase != null) continue;
            var d = Dist(from, w.transform.position);
            if (d < best && !InSight(w.transform)) continue;
            if (d < best) { best = d; found = w; }
        }
        return found;
    }

    private static WorldButton NearestButton(Vector3 from, out float best)
    {
        WorldButton found = null;
        best = float.MaxValue;
        foreach (var b in UnityEngine.Object.FindObjectsOfType<WorldButton>())
        {
            if (b == null || b.tempCantUse || !b.gameObject.activeInHierarchy) continue;
            var d = Dist(from, b.transform.position);
            if (d < best && !InSight(b.transform)) continue;
            if (d < best && BeneathSpots.CaseName(b, out var sold) != null && sold) continue;
            if (d < best) { best = d; found = b; }
        }
        return found;
    }
}
