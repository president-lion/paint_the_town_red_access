using PaintTheTownRedAccess;
using Xunit;

public class BeneathTextTests
{
    [Theory]
    [InlineData("Press 'E' to buy for <color=#FFD700>450 Gold</color>", 450)]
    [InlineData("Press 'E' to open door with <color=#ffd700>1200 Gold</color>", 1200)]
    [InlineData("Press 'E' to buy <color=#AA00FF>7 Lives</color>", -1)]
    [InlineData("Press 'E' to go Beneath as 'Brawler'", -1)]
    [InlineData("", -1)]
    [InlineData(null, -1)]
    public void ReadsThePrice(string prompt, int cost) => Assert.Equal(cost, BeneathText.Cost(prompt, "FFD700"));

    [Theory]
    [InlineData(300f, "5 minutes")]
    [InlineData(61f, "1 minute 1 second")]
    [InlineData(59.2f, "1 minute")]
    [InlineData(12f, "12 seconds")]
    [InlineData(-3f, "0 seconds")]
    public void SaysTime(float seconds, string words) => Assert.Equal(words, BeneathText.Duration(seconds));

    [Fact]
    public void CountdownSpeaksOnlyAtMarks()
    {
        var c = new BeneathText.Countdown();
        var said = new List<string>();
        for (var s = 120; s >= 0; s--) if (c.Next($"survive {s}") is { } line) said.Add(line);
        Assert.Equal(new[] { "survive 120", "60 seconds", "30 seconds", "10 seconds", "5 seconds" }, said);
        Assert.Equal("challenge won", c.Next("challenge won"));
        Assert.Null(c.Next("challenge won"));
        Assert.Null(c.Next(""));
        Assert.Equal("survive 90", c.Next("survive 90"));
    }

    [Fact]
    public void CountdownThatStartsWithoutItsNumber()
    {
        var c = new BeneathText.Countdown();
        Assert.Equal("kill them all", c.Next("kill them all"));
        Assert.Equal("90 seconds", c.Next("kill them all 90"));
        Assert.Null(c.Next("kill them all 89"));
    }

    [Fact]
    public void BossHealthIsSaidOncePerMark()
    {
        var f = new BeneathText.Falling();
        Assert.Equal(-1, f.Next(1f));
        Assert.Equal(75, f.Next(0.74f));
        Assert.Equal(-1, f.Next(0.7f));
        Assert.Equal(25, f.Next(0.2f));
        Assert.Equal(-1, f.Next(0f));
        f.Reset();
        Assert.Equal(75, f.Next(0.75f));
    }
}
