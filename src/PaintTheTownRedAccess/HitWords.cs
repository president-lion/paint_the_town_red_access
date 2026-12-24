namespace PaintTheTownRedAccess;

/// <summary>
/// Words for one of your hits (HitCalls): which part of the body the game says was struck, and a verb
/// from the weapon's sound type (WeaponSoundData.WeaponType), how hard it was, and whether the part
/// came off or the hit killed. Unity-free so it can be tested.
/// </summary>
public static class HitWords
{
    // WeaponSoundData.WeaponType values (dump.cs)
    private const int Club = 1, Dagger = 2, Sword = 3, Axe = 4, AxeSmall = 5, ClubGlass = 7, Baton = 9,
        LaserKatana = 11, Nunchuks = 14, Punch = 18, Kick = 19, Guitar = 20, Fruit = 21, Ball = 22,
        Mic = 26, MutantArm = 27, MageStaff = 28;

    private static readonly int[] Guns = { 6, 8, 10, 12, 13, 15, 16, 17, 23, 24, 25, 29, 30, 31 };

    public static bool IsBlade(int type) => type is Dagger or Sword or Axe or AxeSmall or LaserKatana;

    /// <summary>The part of the body a Bodypart object stands for, from its name, or null if unknown.</summary>
    public static string? Part(string objectName)
    {
        var n = objectName.ToLowerInvariant();
        var side = n.Contains("left") || n.EndsWith(".l") || n.EndsWith("_l") ? "left " :
                   n.Contains("right") || n.EndsWith(".r") || n.EndsWith("_r") ? "right " : "";
        if (n.Contains("head") || n.Contains("skull") || n.Contains("face")) return "head";
        if (n.Contains("neck")) return "neck";
        if (n.Contains("hand") || n.Contains("finger")) return side + "hand";
        if (n.Contains("forearm") || n.Contains("lowerarm") || n.Contains("upperarm") || n.Contains("arm")
            || n.Contains("shoulder") || n.Contains("elbow")) return side + "arm";
        if (n.Contains("foot") || n.Contains("toe")) return side + "foot";
        if (n.Contains("thigh") || n.Contains("leg") || n.Contains("calf") || n.Contains("knee") || n.Contains("shin"))
            return side + "leg";
        if (n.Contains("hip") || n.Contains("pelvis")) return "hips";
        if (n.Contains("chest") || n.Contains("spine") || n.Contains("torso") || n.Contains("body")
            || n.Contains("stomach") || n.Contains("belly")) return "body";
        return null;
    }

    public static string Verb(int type, float damage, bool severed, bool killed)
    {
        if (severed) return IsBlade(type) ? "sliced off" : "tore off";
        if (Array.IndexOf(Guns, type) >= 0) return killed ? "blew away" : "shot";
        switch (type)
        {
            case Punch: return killed ? "knocked out" : damage >= 0.5f ? "decked" : "punched";
            case Kick: return "kicked";
            case Dagger: return "stabbed";
            case Sword: case LaserKatana: return killed ? "cut down" : "slashed";
            case Axe: case AxeSmall: return "chopped";
            case Baton: return "zapped";
            case Nunchuks: return "whipped";
            case Fruit: case Ball: return "bonked";
            case MutantArm: return "mauled";
        }
        // Clubs, bottles, guitars, mics, staffs and everything else blunt: by how hard.
        if (killed) return damage >= 0.6f ? "pulped" : "flattened";
        return damage >= 0.9f ? "obliterated" : damage >= 0.6f ? "smashed" : damage >= 0.3f ? "bashed" : "smacked";
    }

    /// <summary>The line spoken, e.g. "smashed their head", or "nice! sliced off their left arm".</summary>
    public static string Line(int type, float damage, string part, bool severed, bool killed)
    {
        var line = string.Format(Strings.HitLine, Verb(type, damage, severed, killed), part);
        return severed || killed || damage >= 0.9f ? Strings.HitNice + line : line;
    }
}
