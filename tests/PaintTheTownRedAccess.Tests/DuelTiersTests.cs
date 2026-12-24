using PaintTheTownRedAccess;
using Xunit;

public class DuelTiersTests
{
    [Fact]
    public void StartsWithOrdinaryPeopleAndWeakWeapons()
    {
        var t = DuelTiers.For(0);
        Assert.Equal(new[] { DuelTiers.Kind.Ordinary }, t.Kinds);
        Assert.Equal(0f, t.ShieldChance);
        Assert.Equal((0, 4), DuelTiers.WeaponRange(t, 11));
    }

    [Fact]
    public void GetsTougherEveryTwoKills()
    {
        Assert.Equal(0, DuelTiers.For(1).Level);
        Assert.Equal(1, DuelTiers.For(2).Level);
        Assert.Contains(DuelTiers.Kind.Big, DuelTiers.For(6).Kinds);
        Assert.Contains(DuelTiers.Kind.Boss, DuelTiers.For(10).Kinds);
        Assert.True(DuelTiers.For(4).ShieldChance > 0f);
    }

    [Fact]
    public void EndsInAnythingGoes()
    {
        var t = DuelTiers.For(40);
        Assert.True(t.Random);
        Assert.Equal(5, t.Kinds.Length);
        Assert.Equal((0, 9), DuelTiers.WeaponRange(t, 10));
    }

    [Fact]
    public void AlwaysLeavesOneWeapon()
    {
        Assert.Equal((0, 0), DuelTiers.WeaponRange(DuelTiers.For(10), 1));
        Assert.Equal((0, -1), DuelTiers.WeaponRange(DuelTiers.For(0), 0));
    }
}
