using PaintTheTownRedAccess;
using Xunit;
using Reading = PaintTheTownRedAccess.PathLogic.Reading;

public class PathLogicTests
{
    private const float None = float.MaxValue;
    private static readonly float[] NoDoor = { None, None, None, None };

    private static List<(int Dir, Reading Reading)> Run(PathLogic p, float from, float to, float[] free,
        float[] door = null, int away = -1, bool turning = false)
    {
        var all = new List<(int, Reading)>();
        for (var t = from; t <= to + 1e-4f; t += 0.1f) all.AddRange(p.Update(t, free, door ?? NoDoor, away, turning));
        return all;
    }

    [Fact]
    public void First_readings_are_silent()
    {
        var p = new PathLogic();
        Assert.Empty(Run(p, 0f, 1f, new[] { 0.5f, 3.5f, 0.5f, 3.5f }));
        Assert.Equal(Reading.Wall, p.State(PathLogic.Ahead));
        Assert.Equal(Reading.Open, p.State(PathLogic.Right));
    }

    [Fact]
    public void A_change_sounds_once()
    {
        var p = new PathLogic();
        Run(p, 0f, 1f, new[] { 3.5f, 0.5f, 3.5f, 0.5f });
        Assert.Equal(new[] { (PathLogic.Right, Reading.Open) }, Run(p, 1.1f, 2f, new[] { 3.5f, 3.5f, 3.5f, 0.5f }));
    }

    [Fact]
    public void A_blip_is_ignored()
    {
        var p = new PathLogic();
        Run(p, 0f, 1f, new[] { 3.5f, 3.5f, 3.5f, 3.5f });
        Assert.Empty(Run(p, 1.1f, 1.1f, new[] { 0.5f, 3.5f, 3.5f, 3.5f }));
        Assert.Empty(Run(p, 1.2f, 2f, new[] { 3.5f, 3.5f, 3.5f, 3.5f }));
    }

    [Fact]
    public void In_between_keeps_the_last_reading()
    {
        var p = new PathLogic();
        Run(p, 0f, 1f, new[] { 0.5f, 3.5f, 3.5f, 3.5f });
        Assert.Empty(Run(p, 1.1f, 2f, new[] { 2f, 2f, 3.5f, 3.5f }));
        Assert.Equal(Reading.Wall, p.State(PathLogic.Ahead));
        Assert.Equal(Reading.Open, p.State(PathLogic.Right));
    }

    [Fact]
    public void The_wall_left_behind_is_quiet()
    {
        var p = new PathLogic();
        Run(p, 0f, 1f, new[] { 3.5f, 3.5f, 0.5f, 3.5f });
        Assert.Empty(Run(p, 1.1f, 2f, new[] { 3.5f, 3.5f, 3.5f, 3.5f }, away: PathLogic.Behind));
    }

    [Fact]
    public void Walls_come_before_doors()
    {
        var p = new PathLogic();
        Run(p, 0f, 1f, new[] { 3.5f, 3.5f, 3.5f, 3.5f });
        var cues = Run(p, 1.1f, 2f, new[] { 3.5f, 0.5f, 3.5f, 3.5f }, new[] { 4f, None, None, None });
        Assert.Equal(new[] { (PathLogic.Right, Reading.Wall), (PathLogic.Ahead, Reading.Door) }, cues);
    }

    [Fact]
    public void Turning_sounds_only_what_comes_ahead_and_the_rest_settles_silently()
    {
        var p = new PathLogic();
        Run(p, 0f, 1f, new[] { 0.5f, 3.5f, 0.5f, 0.5f });
        // A quarter turn to the right: the gap comes round to ahead, the others all change.
        var turned = new[] { 3.5f, 0.5f, 0.5f, 3.5f };
        Assert.Equal(new[] { (PathLogic.Ahead, Reading.Open) }, Run(p, 1.1f, 1.4f, turned, turning: true));
        Assert.Empty(Run(p, 1.5f, 2.5f, turned));
        Assert.Equal(Reading.Wall, p.State(PathLogic.Right));
        Assert.Equal(Reading.Open, p.State(PathLogic.Left));
    }

    [Fact]
    public void A_gap_swept_past_quickly_is_still_heard()
    {
        var p = new PathLogic();
        Run(p, 0f, 1f, new[] { 0.5f, 0.5f, 0.5f, 0.5f });
        var heard = new List<(int Dir, Reading Reading)>();
        // 30 looks a second; the gap is ahead for a tenth of a second.
        for (var i = 0; i < 12; i++)
        {
            var gap = i is >= 4 and < 8;
            heard.AddRange(p.Update(1.1f + i * 0.034f, new[] { gap ? 3.5f : 0.5f, 0f, 0f, 0f }, NoDoor, -1, true));
        }
        Assert.Equal(new[] { (PathLogic.Ahead, Reading.Open), (PathLogic.Ahead, Reading.Wall) }, heard);
    }

    [Fact]
    public void Path_sounds_are_audible_and_do_not_clip()
    {
        foreach (var s in new[] { WavSynth.DoubleKnock(), WavSynth.Air(), WavSynth.Bell() })
        {
            var peak = s.Max(MathF.Abs);
            Assert.InRange(peak, 0.2f, 1f);
            Assert.True(MathF.Abs(s[^1]) < 0.05f, "ends without a click");
        }
    }

    [Fact]
    public void Spoken_picture_reads_plainly()
    {
        var none = new List<string>();
        Assert.Equal("open ahead and left; door behind; blocked right",
            Strings.PathsAround(new() { "ahead", "left" }, new() { "behind" }, none, new() { "right" }));
        Assert.Equal("blocked ahead, right, behind and left",
            Strings.PathsAround(none, none, none, new() { "ahead", "right", "behind", "left" }));
    }
}
