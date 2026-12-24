namespace PaintTheTownRedAccess;

/// <summary>
/// Decisions behind the fight sounds (FightCues) and the U key's wording.
/// Pure logic - no Unity types - so it is unit tested.
/// </summary>
internal static class FightLogic
{
    public enum Change { None, Down, GotUp, Killed }

    /// <summary>What happened to an enemy since the last look. Death wins over being knocked down.</summary>
    public static Change Fate(bool wasDown, bool isDown, bool isDead) =>
        isDead ? Change.Killed : isDown && !wasDown ? Change.Down : wasDown && !isDown ? Change.GotUp : Change.None;

    // A block covers 80 degrees to each side, so from about 100 on you are open. Leaving takes a
    // clear turn or some distance, so an enemy on the edge does not set the sound off again and again.
    public const float BehindEnter = 105f, BehindLeave = 85f, CloseEnter = 4f, CloseLeave = 5.5f;

    public static bool Behind(bool was, float right, float forward)
    {
        var dist = MathF.Sqrt(right * right + forward * forward);
        if (dist < 0.05f) return was;
        var angle = MathF.Abs(MathF.Atan2(right, forward)) * 180f / MathF.PI;
        return was ? angle > BehindLeave && dist < CloseLeave : angle > BehindEnter && dist < CloseEnter;
    }

    /// <summary>
    /// A blow that met the guard. The game also calls it landed when the block took all of it, and takes
    /// nothing off a hit from outside the guard's angle, so the health it cost tells the difference.
    /// </summary>
    public static bool Blocked(bool landed, bool blocking, float damage, float before, float after) =>
        landed && blocking && before > 0f && damage > 0f && before - after < damage * 0.9f && after > 0f;

    /// <summary>Volume of the low health loop: 1 at the threshold, up to 2.5 near death.</summary>
    public static float LowHealthVolume(float health, float threshold) =>
        1f + 1.5f * Math.Clamp(1f - health / threshold, 0f, 1f);

    /// <summary>Running wore the stamina out. A kick takes it from full to nothing in one go, which is not that.</summary>
    public static bool WornOut(float before, float now) => now <= 0.001f && before > 0.001f && before < 0.2f;

    public static string Percent(float part) => ((int)MathF.Round(Math.Clamp(part, 0f, 1f) * 100f)).ToString();

    /// <summary>"machete, condition 80. 12 shots"; a gun's shots come first, it is the first thing to know.</summary>
    /// <summary>"person wielding machete", "pirate with wooden shield", "person wielding katana and steel shield".</summary>
    public static string Armed(string who, string weapon, string shield)
    {
        if (string.IsNullOrWhiteSpace(weapon)) weapon = null;
        if (string.IsNullOrWhiteSpace(shield)) shield = null;
        if (weapon != null && shield != null) return string.Format(Strings.WieldingAndShield, who, weapon, shield);
        if (weapon != null) return string.Format(Strings.Wielding, who, weapon);
        return shield != null ? string.Format(Strings.WithShield, who, shield) : who;
    }

    public static string Weapon(string name, int? shots, bool endlessShots, float condition, bool unbreakable)
    {
        if (name == null) return Strings.Fists;
        var s = name;
        if (endlessShots) s += ", " + Strings.EndlessShots;
        else if (shots is { } n) s += ", " + (n == 0 ? Strings.NoShots : n == 1 ? Strings.OneShot : string.Format(Strings.Shots, n));
        return s + ", " + (unbreakable ? Strings.Unbreakable : string.Format(Strings.Condition, Percent(condition)));
    }

    /// <summary>"power 25 of 60, shockwave ready". Names are those of the powers that can be paid for now.</summary>
    public static string Power(float power, IReadOnlyList<(string Name, float Needs)> powers)
    {
        var top = 0f;
        var ready = new List<string>();
        foreach (var p in powers)
        {
            top = MathF.Max(top, p.Needs);
            if (p.Needs > 0f && power >= p.Needs) ready.Add(p.Name);
        }
        var s = top > 0f ? string.Format(Strings.PowerOf, (int)power, (int)top) : string.Format(Strings.PowerIs, (int)power);
        return ready.Count == 0 ? s : s + ", " + string.Format(Strings.Ready, string.Join(", ", ready));
    }

    /// <summary>"7 enemies left, 2 of them down".</summary>
    public static string Left(int hostile, int down, int neutral)
    {
        var s = hostile == 0 ? Strings.NoEnemies : hostile == 1 ? Strings.EnemyLeft : string.Format(Strings.EnemiesLeft, hostile);
        if (down > 0) s += ", " + string.Format(Strings.SomeDown, down);
        if (neutral > 0) s += ", " + string.Format(Strings.SomeNeutral, neutral);
        return s;
    }

    public enum Swing { Normal, Heavy, Lethal }

    /// <summary>Block strength of a guard: WeaponBase.StandardBlockStrength 0.129 times the item's blockStrength (GetPunched).</summary>
    public const float StandardBlockStrength = 0.129f;

    /// <summary>A hit through your guard of this much health or more is called heavy.</summary>
    public const float HeavyThrough = 0.3f;

    /// <summary>
    /// How bad an attack that is starting would be if you only block it: the blow this attacker is
    /// expected to deal, less what a block takes off (GetPunched: damage - 0.129 * blockStrength).
    /// Lethal when what gets through would empty your health.
    /// </summary>
    public static Swing Danger(float expected, float blockStrength, float health)
    {
        if (expected <= 0f) return Swing.Normal;
        var through = expected - StandardBlockStrength * blockStrength;
        if (through >= health) return Swing.Lethal;
        return through >= HeavyThrough ? Swing.Heavy : Swing.Normal;
    }
}
