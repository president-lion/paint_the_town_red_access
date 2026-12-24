using PaintTheTownRedAccess;
using Xunit;

public class FightLogicTests
{
    [Theory]
    [InlineData(null, null, "person")]
    [InlineData("machete", null, "person wielding machete")]
    [InlineData(null, "wooden shield", "person with wooden shield")]
    [InlineData("katana", "steel shield", "person wielding katana and steel shield")]
    [InlineData(" ", "", "person")]
    public void SaysWhatTheyHold(string weapon, string shield, string said) =>
        Assert.Equal(said, FightLogic.Armed("person", weapon, shield));

    [Fact]
    public void DeathWinsOverAFall()
    {
        Assert.Equal(FightLogic.Change.Killed, FightLogic.Fate(false, true, true));
        Assert.Equal(FightLogic.Change.Killed, FightLogic.Fate(true, false, true));
        Assert.Equal(FightLogic.Change.Down, FightLogic.Fate(false, true, false));
        Assert.Equal(FightLogic.Change.None, FightLogic.Fate(true, true, false));
        Assert.Equal(FightLogic.Change.GotUp, FightLogic.Fate(true, false, false));
    }

    [Fact]
    public void BehindIsCloseAndOutsideTheGuard()
    {
        Assert.True(FightLogic.Behind(false, 0f, -2f));
        Assert.True(FightLogic.Behind(false, 2f, -1f));
        Assert.False(FightLogic.Behind(false, 0f, 2f));
        Assert.False(FightLogic.Behind(false, 2f, -0.1f)); // straight to the side: not yet
        Assert.True(FightLogic.Behind(true, 2f, -0.1f));   // but still behind for one who was
        Assert.False(FightLogic.Behind(false, 0f, -5f));
        Assert.True(FightLogic.Behind(true, 0f, -5f));
        Assert.False(FightLogic.Behind(true, 0f, -6f));
        Assert.False(FightLogic.Behind(true, 1f, 1f));
    }

    // Real blows from the logs.
    [Theory]
    [InlineData(true, true, 0.27f, 0.64f, 0.64f, true)]   // stopped
    [InlineData(true, true, 0.60f, 0.40f, 0.25f, true)]   // mostly stopped
    [InlineData(true, true, 0.10f, 0.90f, 0.80f, false)]  // came past the guard
    [InlineData(true, false, 0.10f, 0.90f, 0.80f, false)]
    [InlineData(false, true, 0.50f, 1f, 1f, false)]       // missed
    [InlineData(true, true, 0.02f, 0f, 0f, false)]        // already dead
    public void TellsABlock(bool landed, bool blocking, float damage, float before, float after, bool blocked) =>
        Assert.Equal(blocked, FightLogic.Blocked(landed, blocking, damage, before, after));

    [Fact]
    public void OnlyRunningWearsYouOut()
    {
        Assert.True(FightLogic.WornOut(0.005f, 0f));
        Assert.False(FightLogic.WornOut(1f, 0f)); // a kick
        Assert.False(FightLogic.WornOut(0f, 0f));
        Assert.False(FightLogic.WornOut(0.1f, 0.05f));
    }

    [Fact]
    public void SaysTheWeapon()
    {
        Assert.Equal("fists", FightLogic.Weapon(null, null, false, 0f, false));
        Assert.Equal("machete, condition 80", FightLogic.Weapon("machete", null, false, 0.8f, false));
        Assert.Equal("revolver, 1 shot, condition 100", FightLogic.Weapon("revolver", 1, false, 1f, false));
        Assert.Equal("revolver, no shots, condition 100", FightLogic.Weapon("revolver", 0, false, 1.2f, false));
        Assert.Equal("ak47, 12 shots, won't break", FightLogic.Weapon("ak47", 12, false, 1f, true));
    }

    [Fact]
    public void SaysPowerAndEnemies()
    {
        var powers = new (string, float)[] { ("shockwave", 20f), ("berserk", 40f), ("smite", 60f) };
        Assert.Equal("power 15 of 60", FightLogic.Power(15.7f, powers));
        Assert.Equal("power 40 of 60, ready: shockwave, berserk", FightLogic.Power(40f, powers));
        Assert.Equal("7 enemies left, 2 down", FightLogic.Left(7, 2, 0));
        Assert.Equal("1 enemy left", FightLogic.Left(1, 0, 0));
        Assert.Equal("no enemies, 12 neutral", FightLogic.Left(0, 0, 12));
    }

    [Fact]
    public void LowHealthGrowsLouder()
    {
        Assert.Equal(1f, FightLogic.LowHealthVolume(0.3f, 0.3f), 3);
        Assert.True(FightLogic.LowHealthVolume(0.1f, 0.3f) > FightLogic.LowHealthVolume(0.2f, 0.3f));
        Assert.Equal(2.5f, FightLogic.LowHealthVolume(0f, 0.3f), 3);
    }
}

public class SwingDangerTests
{
    [Theory]
    [InlineData(0f, 1f, 1f, 0)]
    [InlineData(0.27f, 1f, 1f, 0)]
    [InlineData(0.46f, 1f, 1f, 1)]
    [InlineData(1.5f, 1f, 1f, 2)]
    [InlineData(0.46f, 1f, 0.3f, 2)]
    [InlineData(0.46f, 2f, 1f, 0)]
    public void WarnsWhenABlockWontSaveYou(float expected, float guard, float health, int want) =>
        Assert.Equal(want, (int)FightLogic.Danger(expected, guard, health));
}
