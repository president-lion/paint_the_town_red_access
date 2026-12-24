namespace PaintTheTownRedAccess;

/// <summary>
/// How the 1 vs 1 man gets harder (Duel). Every two kills the next opponent can be a tougher kind of
/// person and carries a stronger weapon (a band of the weapons ranked by WeaponBase.maxDamage, 0 the
/// weakest, 1 the strongest), and from the third step on may carry a shield. After the last step
/// anything goes: any kind, any weapon. Unity-free so it can be tested.
/// </summary>
public static class DuelTiers
{
    /// <summary>Kinds of human opponent; monsters are never used.</summary>
    public enum Kind { Ordinary, Guard, Big, Odd, Boss }

    public readonly record struct Tier(int Level, Kind[] Kinds, float WeaponLow, float WeaponHigh, float ShieldChance, bool Random);

    public const int KillsPerStep = 2;

    private static readonly Tier[] Steps =
    {
        new(0, new[] { Kind.Ordinary }, 0f, 0.4f, 0f, false),
        new(1, new[] { Kind.Ordinary }, 0.2f, 0.6f, 0f, false),
        new(2, new[] { Kind.Ordinary, Kind.Guard }, 0.3f, 0.75f, 0.4f, false),
        new(3, new[] { Kind.Guard, Kind.Big }, 0.4f, 0.9f, 0.5f, false),
        new(4, new[] { Kind.Guard, Kind.Big, Kind.Odd }, 0.55f, 1f, 0.5f, false),
        new(5, new[] { Kind.Big, Kind.Odd, Kind.Boss }, 0.65f, 1f, 0.6f, false),
    };

    private static readonly Tier Anything =
        new(6, new[] { Kind.Ordinary, Kind.Guard, Kind.Big, Kind.Odd, Kind.Boss }, 0f, 1f, 0.5f, true);

    public static int Levels => Steps.Length + 1;

    /// <summary>The tier for the opponent who comes after this many kills.</summary>
    public static Tier For(int kills)
    {
        var step = Math.Max(0, kills) / KillsPerStep;
        return step < Steps.Length ? Steps[step] : Anything;
    }

    /// <summary>
    /// The index range in a list of <paramref name="count"/> weapons sorted weakest first that a tier
    /// may pick from (at least one weapon).
    /// </summary>
    public static (int from, int to) WeaponRange(Tier t, int count)
    {
        if (count <= 0) return (0, -1);
        var from = (int)Math.Floor(t.WeaponLow * (count - 1));
        var to = (int)Math.Ceiling(t.WeaponHigh * (count - 1));
        from = Math.Clamp(from, 0, count - 1);
        to = Math.Clamp(to, from, count - 1);
        return (from, to);
    }
}
