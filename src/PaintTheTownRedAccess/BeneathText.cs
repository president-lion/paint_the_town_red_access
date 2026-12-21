using System.Globalization;
using System.Text.RegularExpressions;

namespace PaintTheTownRedAccess;

/// <summary>Wording and counting for the Beneath. Pure logic - no Unity types - so it is unit tested.</summary>
internal static class BeneathText
{
    private static readonly Regex TrailingNumber = new(@"^(.*\D)\s+(\d+)$", RegexOptions.Compiled);

    /// <summary>
    /// The price in one of the game's prompts, -1 when it asks for no gold. The game colours the
    /// price with its gold colour in every language: "buy X for &lt;color=#FFD700&gt;500 Gold&lt;/color&gt;".
    /// </summary>
    public static int Cost(string prompt, string goldHex)
    {
        if (string.IsNullOrEmpty(prompt) || string.IsNullOrEmpty(goldHex)) return -1;
        var m = Regex.Match(prompt, "<color=#" + Regex.Escape(goldHex) + @">\s*(\d+)", RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : -1;
    }

    /// <summary>"survive 119" -> ("survive", 119); without a number at the end the number is -1.</summary>
    public static (string Label, int Seconds) SplitCountdown(string text)
    {
        var m = TrailingNumber.Match(text ?? "");
        return m.Success && int.TryParse(m.Groups[2].Value, out var n) ? (m.Groups[1].Value.Trim(), n) : (text ?? "", -1);
    }

    /// <summary>135 -> "2 minutes 15 seconds".</summary>
    public static string Duration(float seconds)
    {
        var s = Math.Max(0, (int)Math.Ceiling(seconds));
        var min = s / 60;
        s %= 60;
        var parts = new List<string>();
        if (min > 0) parts.Add(string.Format(min == 1 ? Strings.Minute : Strings.Minutes, min));
        if (s > 0 || min == 0) parts.Add(string.Format(s == 1 ? Strings.Second : Strings.Seconds, s));
        return string.Join(" ", parts);
    }

    /// <summary>
    /// The challenge text counts down in its last word, once a second. This says the whole text
    /// when it is new and after that only the time left at a few marks.
    /// </summary>
    internal sealed class Countdown
    {
        private static readonly int[] Marks = { 60, 30, 10, 5 };
        private string _label = "";
        private int _last = -1;

        /// <summary>What to say for the text now showing, null for nothing.</summary>
        public string Next(string text)
        {
            if (string.IsNullOrEmpty(text)) { _label = ""; _last = -1; return null; }
            var (label, seconds) = SplitCountdown(text);
            var was = _last;
            _last = seconds;
            if (label != _label) { _label = label; return text; }
            if (seconds < 0) return null;
            if (was < 0) return string.Format(Strings.Seconds, seconds);
            foreach (var m in Marks)
                if (was > m && seconds <= m) return string.Format(Strings.Seconds, seconds);
            return null;
        }
    }

    /// <summary>A boss's health, said as it falls past three quarters, half, a quarter and a tenth.</summary>
    internal sealed class Falling
    {
        private static readonly int[] Marks = { 75, 50, 25, 10 };
        private int _last = 100;

        public void Reset() => _last = 100;

        /// <summary>The mark just passed, -1 for none. Two at once give the lower one.</summary>
        public int Next(float fraction)
        {
            var now = (int)Math.Ceiling(Math.Clamp(fraction, 0f, 1f) * 100f);
            var was = _last;
            _last = now;
            var said = -1;
            if (now <= 0) return -1;
            foreach (var m in Marks) if (was > m && now <= m) said = m;
            return said;
        }
    }
}
