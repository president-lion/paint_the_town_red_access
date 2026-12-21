using PaintTheTownRedAccess;
using Xunit;

public class ReachBookTests
{
    [Theory]
    [InlineData("BeerBottle(Clone)", "BeerBottle")]
    [InlineData("PortGlass (1)", "PortGlass")]
    [InlineData("SaloonChair4", "SaloonChair4")]
    [InlineData("ObsidianClub1(Clone)", "ObsidianClub1")]
    [InlineData("Mug (2)(Clone)", "Mug")]
    public void Copies_of_a_weapon_share_a_key(string name, string key) => Assert.Equal(key, ReachBook.Key(name));

    [Fact]
    public void Unknown_until_swung()
    {
        var b = new ReachBook();
        Assert.Equal(-1f, b.Get("Spear"));
        Assert.True(b.Add("Spear", 2.6f, false, 2f));
        Assert.Equal(2.6f, b.Get("Spear"));
    }

    [Fact]
    public void One_odd_swing_changes_nothing()
    {
        var b = new ReachBook();
        foreach (var r in new[] { 1.6f, 1.6f, 1.6f }) b.Add("Mug", r, false, 1.6f);
        Assert.False(b.Add("Mug", 0.7f, false, 1.6f));
        Assert.Equal(1.6f, b.Get("Mug"));
    }

    [Fact]
    public void A_swing_cut_short_by_a_hit_only_counts_when_longer()
    {
        var b = new ReachBook();
        Assert.False(b.Add("Chair", 1.1f, true, 1.8f));
        Assert.Equal(-1f, b.Get("Chair"));
        Assert.True(b.Add("Chair", 2f, true, 1.8f));
    }

    [Fact]
    public void Nonsense_is_ignored()
    {
        var b = new ReachBook();
        Assert.False(b.Add("Mug", 0f, false, 1f));
        Assert.False(b.Add("Mug", float.NaN, false, 1f));
        Assert.False(b.Add("Mug", 40f, false, 1f));
    }

    [Fact]
    public void Old_swings_drop_out()
    {
        var b = new ReachBook();
        for (var i = 0; i < 5; i++) b.Add("Axe", 1.5f, false, 1.5f);
        for (var i = 0; i < 5; i++) b.Add("Axe", 2f, false, 1.5f);
        Assert.Equal(2f, b.Get("Axe"));
    }

    [Fact]
    public void Survives_a_restart_and_a_damaged_file()
    {
        var b = new ReachBook();
        b.Add("Pool Cue", 2.25f, false, 1f);
        b.Add("fists", 1.3f, false, 2f);
        var again = new ReachBook();
        again.Load(b.Save() + "garbage\r\nBroken\tx y\r\n");
        Assert.Equal(2.25f, again.Get("pool cue"));
        Assert.Equal(1.3f, again.Get("fists"));
        Assert.Equal(-1f, again.Get("Broken"));
    }
}
