using System.Text;

namespace PaintTheTownRedAccess;

/// <summary>
/// Words for who someone is, from the game's own Enemy.eAppearance (EnemyAppearance.EnumEnemyAppearance
/// names, passed in as text so this stays Unity-free). Special names come from Strings; anything else
/// is the enum name split into words, without the group prefix and male/female.
/// </summary>
public static class EnemyNames
{
    private static readonly Dictionary<string, string> Special = new()
    {
        ["Disco"] = Strings.WhoDisco,
        ["DiscoFemale"] = Strings.WhoDisco,
        ["DiscoBouncer"] = Strings.WhoBouncer,
        ["BikerBossPrison"] = Strings.WhoBikerBoss,
        ["PrisonerBig"] = Strings.WhoBigPrisoner,
        ["Specials_PrisonMuscles"] = Strings.WhoMusclePrisoner,
        ["Specials_TricksterPrisonerBig"] = Strings.WhoTricksterBigPrisoner,
        ["Arena_BlackbeardBouncer"] = Strings.WhoBlackbeardBouncer,
        ["Specials_TheEndBoss"] = Strings.WhoTheEndBoss,
        ["SaloonAmigoMale"] = Strings.WhoAmigo,
        ["BikerBartender"] = Strings.WhoBartender,
    };

    private static readonly string[] Prefixes = { "Specials_", "BeneathBase_BeneathBase", "BeneathBase_", "Arena_", "Player_" };

    /// <summary>The name for an appearance, or null when there is none (None, custom looks).</summary>
    public static string? ForAppearance(string appearance)
    {
        if (string.IsNullOrEmpty(appearance) || appearance == "None" || appearance.StartsWith("CustomAppearance")) return null;
        if (Special.TryGetValue(appearance, out var s)) return s;
        var n = appearance;
        foreach (var p in Prefixes)
            if (n.StartsWith(p)) { n = n.Substring(p.Length); break; }
        if (n.EndsWith("Female")) n = n[..^6];
        else if (n.EndsWith("Male")) n = n[..^4];
        var sb = new StringBuilder();
        for (var i = 0; i < n.Length; i++)
        {
            var c = n[i];
            if (c == '_') { sb.Append(' '); continue; }
            if (i > 0 && char.IsUpper(c) && !char.IsUpper(n[i - 1]) && n[i - 1] != '_') sb.Append(' ');
            sb.Append(char.ToLowerInvariant(c));
        }
        var words = sb.ToString().Trim();
        if (words.StartsWith("blackbeard")) words = "B" + words.Substring(1); // a name
        return words.Length == 0 ? null : words;
    }
}
