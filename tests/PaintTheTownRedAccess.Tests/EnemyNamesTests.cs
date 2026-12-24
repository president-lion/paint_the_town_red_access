using PaintTheTownRedAccess;
using Xunit;

public class EnemyNamesTests
{
    [Theory]
    [InlineData("Blackbeard", "Blackbeard")]
    [InlineData("DiscoBoss", "disco boss")]
    [InlineData("BikerBossPrison", "biker boss")]
    [InlineData("PirateCaptain", "pirate captain")]
    [InlineData("PirateFemale", "pirate")]
    [InlineData("Disco", "disco goer")]
    [InlineData("Specials_PrisonRiotGuard", "prison riot guard")]
    [InlineData("Arena_BlackbeardBouncer", "Blackbeard's bouncer")]
    [InlineData("BeneathBase_BeneathBaseColonel", "colonel")]
    [InlineData("Specials_TricksterDJ", "trickster dj")]
    [InlineData("None", null)]
    [InlineData("CustomAppearance3", null)]
    public void NamesWhoTheyAre(string appearance, string? name) => Assert.Equal(name, EnemyNames.ForAppearance(appearance));
}
