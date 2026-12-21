using Il2Cpp;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// What there is to find in the Beneath and its hub, for the scanner, and the names of what is
/// for sale. The Beneath's levels are generated, so nothing here comes from MapData.
///
/// The game's own compass decides what is given away (Compass.LateUpdate, decompiled): the exit
/// and the shop are always on it; challenge rooms and the pursuer only with the Compass upgrade.
/// Without it those are listed once you are near enough to see them.
/// </summary>
internal static class BeneathSpots
{
    private const float SeenWithin = 25f;

    private static readonly Dictionary<string, Transform> _markers = new();

    public static void OnSceneLoaded() => _markers.Clear();

    /// <summary>The Beneath proper, or its hub.</summary>
    public static bool Here => GameManager.IsBeneath || Hub;

    public static bool Hub => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "BeneathHub";

    /// <summary>The Compass upgrade: challenge rooms and the pursuer show wherever they are.</summary>
    public static bool FullCompass
    {
        get
        {
            var c = Il2Cpp.Compass.Instance;
            return c != null ? c.compassUnlockLevel >= 3 : Beneath.IsUpgradeUnlocked(Beneath.ProgressionUpgrades.Compass1);
        }
    }

    // ---- places ---------------------------------------------------------------------------

    /// <summary>Things to walk up to and use. Exits are listed by the scanner itself.</summary>
    public static IEnumerable<(Transform Spot, string Name)> Places()
    {
        if (!Here) yield break;

        foreach (var x in All<RunStartZone>()) yield return (x.transform, Strings.BnRunStart);
        foreach (var x in All<PersistentUpgradeZone>()) yield return (x.transform, Strings.BnUpgrades);
        foreach (var x in All<ClassSelectZone>()) yield return (x.transform, ClassStand(x));
        foreach (var x in All<ClassSelectZoneNoClass>()) yield return (x.transform, Strings.BnClassLocked);
        if (Hub) yield break;

        foreach (var x in All<BeneathShop>())
        {
            var door = x.guidingLightStart;
            yield return (door != null ? door : x.transform, Strings.BnShop);
        }
        foreach (var x in All<BeneathEnchantStation>()) yield return (x.transform, Strings.BnEnchant);
        foreach (var x in All<BeneathGuidingLightStation>()) yield return (x.transform, Strings.BnGuidingLight);
        foreach (var x in All<BeneathPursuerSummonStation>()) yield return (x.transform, Strings.BnSummon);
        foreach (var x in All<SacrificialChest>())
            yield return (x.transform, (x.isGold ? Strings.BnChestGold : Strings.BnChestHealth) + (x.hasUsed ? ", " + Strings.BnUsed : ""));
        foreach (var x in All<BeneathChallengeChest>())
            yield return (x.transform, Strings.BnChallengeChest + (x.opened ? ", " + Strings.BnOpen : x.ready ? "" : ", " + Strings.BnClosed));
        foreach (var x in All<PursuerCaptureDevice>()) yield return (x.transform, Strings.BnCapture);
        foreach (var x in All<IslandAltar>()) yield return (x.transform, Strings.BnAltar);
        foreach (var x in All<IronMaiden>()) yield return (x.transform, Strings.BnIronMaiden);

        var c = Il2Cpp.Compass.Instance;
        if (c == null) yield break;
        var full = FullCompass;
        for (var i = 0; i < c.numChallenges && i < c.challenges.Length; i++)
        {
            var at = c.challenges[i];
            if (!full && !Near(at, SeenWithin)) continue;
            var room = c.challengeRooms[i];
            yield return (Marker("challenge" + i, at), Strings.BnChallenge + (room != null && room.Started ? ", " + Strings.BnUsed : ""));
        }
        if (c.hasApostate) yield return (Marker("captive", c.apostatePosition), Strings.BnCaptive);
    }

    /// <summary>Ways out that are not a plain exit or door.</summary>
    public static IEnumerable<(Transform Spot, string Name)> Exits()
    {
        if (!Here) yield break;
        foreach (var x in All<BeneathShortcutPortal>()) yield return (x.transform, Strings.BnShortcut);
        foreach (var x in All<BossDoorTrigger>()) yield return (x.transform, Strings.BnBossDoor);
        foreach (var x in All<Ladder>()) yield return (x.transform, Strings.BnLadder);
    }

    /// <summary>The pursuers it is fair to tell about: near, or shown by the compass.</summary>
    public static IEnumerable<EnemyGhost> Pursuers()
    {
        if (!GameManager.IsBeneath) yield break;
        var full = Beneath.PursuerActive && FullCompass;
        foreach (var g in All<EnemyGhost>())
            if (full || Near(g.transform.position, SeenWithin)) yield return g;
    }

    // ---- things for sale --------------------------------------------------------------------

    /// <summary>"healing, 500 gold"; null when the button is no display case.</summary>
    public static string CaseName(WorldButton b, out bool sold)
    {
        sold = false;
        var dc = b.GetComponent<BeneathDisplayCase>();
        if (dc == null) return null;
        sold = dc.hasBeenUsed;
        // The button's own text is the game's "buy X for 500 Gold", already translated.
        var text = TextClean.Clean(b.interactUIText);
        if (dc.isItem && string.IsNullOrWhiteSpace(text)) text = ItemName(dc.item);
        return string.IsNullOrWhiteSpace(text) ? Strings.BnDisplayCase : text;
    }

    public static string CaseTip(WorldButton b)
    {
        var dc = b.GetComponent<BeneathDisplayCase>();
        return dc != null && dc.isItem ? ItemTip(dc.item) : null;
    }

    public static string ItemName(Beneath.Item item)
    {
        var info = Beneath.GetItemInfo(item);
        return info == null ? null : TextClean.Clean(info.name);
    }

    public static string ItemTip(Beneath.Item item)
    {
        var info = Beneath.GetItemInfo(item);
        return info == null ? null : TextClean.Clean(info.description);
    }

    /// <summary>Name of a weapon or item lying about, with its price when it is the shop's.</summary>
    public static string ThingName(Weapon w)
    {
        var item = w.TryCast<BeneathItemPickup>();
        var name = item != null ? ItemName(item.item) : null;
        if (string.IsNullOrWhiteSpace(name)) name = TextClean.ThingName(w.gameObject.name);
        return w.isInShop ? $"{name}, {string.Format(Strings.BnGold, Price(w, item))}" : name;
    }

    /// <summary>What the shop asks for it now.</summary>
    public static int Price(Weapon w, BeneathItemPickup item) => item != null ? Beneath.GetItemCost() : w.ModifiedCost();

    public static string PickupName(Pickup p)
    {
        if (p.gold > 0) return string.Format(Strings.BnGold, p.gold);
        if (p.energy > 0) return string.Format(Strings.BnEnergy, p.energy);
        if (p.shard > 0) return Strings.BnShard;
        return TextClean.ThingName(p.gameObject.name);
    }

    // ---- helpers ------------------------------------------------------------------------------

    private static string ClassStand(ClassSelectZone z)
    {
        var name = string.Format(Strings.BnClass, ClassOf(z)?.name ?? TextClean.ThingName(z.classType.ToString()));
        return Beneath.CurrentClass == z.classType ? name + ", " + Strings.BnSelected : name;
    }

    public static PTTRPlayer.Class ClassOf(ClassSelectZone z)
    {
        var all = PTTRPlayer.classes;
        var i = (int)z.classType;
        return all != null && i >= 0 && i < all.Length ? all[i] : null;
    }

    private static IEnumerable<T> All<T>() where T : Component
    {
        foreach (var x in UnityEngine.Object.FindObjectsOfType<T>())
            if (x != null && x.gameObject.activeInHierarchy) yield return x;
    }

    private static bool Near(Vector3 at, float within)
    {
        var p = Game.Player;
        return p != null && (at - p.transform.position).sqrMagnitude < within * within;
    }

    /// <summary>The scanner works on transforms; this gives a bare position one.</summary>
    private static Transform Marker(string key, Vector3 at)
    {
        if (!_markers.TryGetValue(key, out var t) || t == null)
            _markers[key] = t = new GameObject("PttrAccessBeneath " + key).transform;
        t.position = at + Vector3.up;
        return t;
    }
}
