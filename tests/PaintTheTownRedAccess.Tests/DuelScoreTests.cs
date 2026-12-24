using PaintTheTownRedAccess;
using Xunit;

public class DuelScoreTests
{
    [Theory]
    [InlineData(0f, 120)]
    [InlineData(30f, 60)]
    [InlineData(60f, 0)]
    [InlineData(90f, 0)]
    public void FastKillsScoreMore(float seconds, int bonus) => Assert.Equal(bonus, DuelScore.SpeedBonus(seconds));

    [Fact]
    public void FistsBeatAKatana()
    {
        Assert.Equal(100, DuelScore.WeaponBonus(null));
        Assert.Equal(70, DuelScore.WeaponBonus(0.3f));
        Assert.Equal(0, DuelScore.WeaponBonus(1.5f));
    }

    [Fact]
    public void AddsItAllUp()
    {
        var s = new DuelScore();
        s.Kill(30f, null);      // 100 + 60 + 100
        s.Block();              // 20
        s.ThrowHit(4f);         // 10 + 20
        s.RunningHit();         // 15
        Assert.Equal(325, s.Total);
        Assert.Contains("score 325", s.Summary(0));
        Assert.Contains("your first score", s.Summary(0));
        Assert.Contains("a new best, beating 300", s.Summary(300));
        Assert.Contains("your best is 400", s.Summary(400));
    }
}
