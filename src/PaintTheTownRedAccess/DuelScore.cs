namespace PaintTheTownRedAccess;

/// <summary>
/// The 1 vs 1 man's score. Every kill is worth 100, plus up to 120 for killing fast (2 a second
/// under a minute) and up to 100 for doing it with something weak: fists give the full 100, a
/// weapon 100 x (1 - its maxDamage). A blocked blow is 20, a hit while running 15, and a thrown
/// weapon that hits 10 plus 5 a metre of throw.
/// </summary>
internal sealed class DuelScore
{
    public const int KillPoints = 100, BlockPoints = 20, RunningHitPoints = 15;

    public int Kills { get; private set; }
    public int Blocks { get; private set; }
    public int ThrowHits { get; private set; }
    public int RunningHits { get; private set; }
    public int SpeedPoints { get; private set; }
    public int WeaponPoints { get; private set; }
    public int ThrowPoints { get; private set; }

    public int Total => Kills * KillPoints + SpeedPoints + WeaponPoints + Blocks * BlockPoints
                        + ThrowPoints + RunningHits * RunningHitPoints;

    /// <param name="seconds">How long the fight took.</param>
    /// <param name="weaponMaxDamage">The killing weapon's maxDamage, or null for fists.</param>
    public void Kill(float seconds, float? weaponMaxDamage)
    {
        Kills++;
        SpeedPoints += SpeedBonus(seconds);
        WeaponPoints += WeaponBonus(weaponMaxDamage);
    }

    public void Block() => Blocks++;
    public void RunningHit() => RunningHits++;

    public void ThrowHit(float metres)
    {
        ThrowHits++;
        ThrowPoints += 10 + (int)MathF.Round(Math.Max(0f, metres) * 5f);
    }

    public static int SpeedBonus(float seconds) =>
        seconds >= 60f ? 0 : (int)MathF.Round((60f - Math.Max(0f, seconds)) * 2f);

    public static int WeaponBonus(float? maxDamage) =>
        maxDamage is not { } d ? 100 : (int)MathF.Round(Math.Clamp(1f - d, 0f, 1f) * 100f);

    /// <summary>What is said when the duel ends.</summary>
    public string Summary(int best)
    {
        var s = string.Format(Strings.DuelOver, Total, Kills, SpeedPoints, WeaponPoints, Blocks, ThrowHits, RunningHits);
        if (Total > best) return s + " " + (best > 0 ? string.Format(Strings.DuelNewBest, best) : Strings.DuelFirstBest);
        return s + " " + string.Format(Strings.DuelBest, best);
    }
}
