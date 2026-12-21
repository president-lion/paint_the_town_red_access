using System.Globalization;
using System.Text.RegularExpressions;

namespace PaintTheTownRedAccess;

/// <summary>
/// Remembers how far each kind of weapon really reached in the player's own swings: the last few
/// per weapon name, answering with the middle one, so one odd swing changes nothing. A swing that
/// connected was cut short by what it hit, so it only counts when it reached further than what is
/// already known. No Unity types: unit tested. WeaponReach feeds it.
/// </summary>
internal sealed class ReachBook
{
    public const int Keep = 5;
    public const float Shortest = 0.4f, Longest = 5f;

    private readonly SortedDictionary<string, List<float>> _swings = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>"BeerBottle(Clone)", "BeerBottle (3)" and "BeerBottle" are one weapon.</summary>
    public static string Key(string objectName) =>
        Regex.Replace(objectName ?? "", @"(\(Clone\)|\s*\(\d+\))", "").Trim();

    /// <summary>The learned reach in metres, or -1 when this weapon has not been swung yet.</summary>
    public float Get(string key)
    {
        if (!_swings.TryGetValue(key, out var s) || s.Count == 0) return -1f;
        var sorted = s.OrderBy(v => v).ToList();
        return sorted[(sorted.Count - 1) / 2]; // the lower middle: better late than a beep that misses
    }

    /// <summary>
    /// Adds one swing. <paramref name="cutShort"/>: it hit something. <paramref name="known"/> is
    /// the reach in use until now. Returns true when the answer for this weapon changed.
    /// </summary>
    public bool Add(string key, float reach, bool cutShort, float known)
    {
        if (string.IsNullOrEmpty(key) || !(reach >= Shortest) || reach > Longest) return false;
        if (cutShort && reach <= known) return false;
        var before = Get(key);
        if (!_swings.TryGetValue(key, out var s)) _swings[key] = s = new List<float>();
        s.Add(reach);
        if (s.Count > Keep) s.RemoveAt(0);
        return Math.Abs(Get(key) - before) > 0.01f;
    }

    public string Save() => string.Concat(_swings.Select(p =>
        p.Key + "\t" + string.Join(" ", p.Value.Select(v => v.ToString("0.00", CultureInfo.InvariantCulture))) + "\r\n"));

    public void Load(string text)
    {
        foreach (var line in (text ?? "").Split('\n'))
        {
            var parts = line.Trim().Split('\t');
            if (parts.Length != 2 || parts[0].Length == 0) continue;
            var s = new List<float>();
            foreach (var v in parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) && f >= Shortest && f <= Longest) s.Add(f);
            if (s.Count > 0) _swings[parts[0]] = s.Skip(Math.Max(0, s.Count - Keep)).ToList();
        }
    }
}
