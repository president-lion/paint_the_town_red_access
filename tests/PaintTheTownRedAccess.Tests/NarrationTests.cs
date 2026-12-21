using PaintTheTownRedAccess;
using Xunit;

public class NarrationTests
{
    [Fact]
    public void SpeaksEachLineOnceAtItsTime()
    {
        var n = new Narration();
        n.Start(100f, (5f, "b"), (0f, "a"), (5f, "c"));
        Assert.Equal("a", n.Next(100f));
        Assert.Null(n.Next(104.9f));
        Assert.Equal("b", n.Next(105f));
        Assert.Equal("c", n.Next(105f));
        Assert.Null(n.Next(200f));
        Assert.True(n.Done);
    }

    [Fact]
    public void AClockThatStandsStillHoldsTheLines()
    {
        var n = new Narration();
        n.Start(10f, (1f, "a"));
        for (var i = 0; i < 50; i++) Assert.Null(n.Next(10.5f));
        Assert.Equal("a", n.Next(11f));
    }

    [Fact]
    public void ANewSceneDropsTheOldOne()
    {
        var n = new Narration();
        n.Start(0f, (1f, "old"));
        n.Start(0.5f, (1f, "new"));
        Assert.Null(n.Next(1.2f));
        Assert.Equal("new", n.Next(1.5f));
        Assert.Null(n.Next(9f));
        n.Start(9f, (0f, "x"));
        n.Stop();
        Assert.Null(n.Next(10f));
    }

    [Fact]
    public void ATypedCaptionIsSaidWholeAndOnce()
    {
        // As the hub types "BENEATH": the full text for a frame, cleared, then a letter each 0.3 s.
        var c = new TypedCaption(0.5f);
        var said = new List<string>();
        void At(float t, string s) { if (c.Next(s, t) is { } line) said.Add(line); }
        At(0f, "BENEATH");
        At(0.1f, "");
        At(5f, "");
        const string word = "BENEATH";
        for (var t = 0f; t < 6f; t += 0.1f) At(22f + t, word[..Math.Min(word.Length, 1 + (int)(t / 0.3f))]);
        Assert.Equal(new[] { "BENEATH" }, said);
        At(40f, "");
        At(41f, word);
        At(42f, word);
        Assert.Equal(2, said.Count);
    }

    [Fact]
    public void RiseFiresOnTheWayUpOnly()
    {
        var r = new Rise();
        Assert.False(r.Up(false));
        Assert.True(r.Up(true));
        Assert.False(r.Up(true));
        Assert.False(r.Up(false));
        Assert.True(r.Up(true));
    }
}
