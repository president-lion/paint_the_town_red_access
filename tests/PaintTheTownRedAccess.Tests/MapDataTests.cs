using PaintTheTownRedAccess;
using Xunit;

public class MapDataTests
{
    public static IEnumerable<object[]> Scenes() =>
        new[] { "PirateCove", "Saloon", "BikerBar", "Disco", "Prison" }.Select(s => new object[] { s });

    [Theory]
    [MemberData(nameof(Scenes))]
    public void EveryWalkSpotIsInItsOwnPlace(string scene)
    {
        var map = MapData.For(scene);
        foreach (var p in map.Places)
            Assert.Equal(p.Name, map.Places[map.At(p.X, p.Y, p.Z)].Name);
    }

    [Theory]
    [MemberData(nameof(Scenes))]
    public void WaysJoinTwoPlacesOnTheirBorder(string scene)
    {
        var map = MapData.For(scene);
        foreach (var w in map.Ways)
        {
            Assert.NotEqual(w.A, w.B);
            foreach (var p in new[] { map.Places[w.A], map.Places[w.B] }) // on stairs the height is between two floors
                Assert.True(p.Holds(w.X, Math.Clamp(w.Y, p.Y0, p.Y1 - 1f), w.Z, 2.5f), $"{p.Name} {w}");
        }
    }

    [Theory]
    [InlineData("PirateCove", 0.5f, 0.1f, -1.5f, "east boardwalk")]
    [InlineData("Saloon", 15.8f, 0f, 17f, "main room")]
    [InlineData("BikerBar", -2.5f, 0f, 7.8f, "main room")]
    [InlineData("Disco", 4.3f, -0.4f, 14.2f, "entrance")]
    [InlineData("Prison", -9.3f, 0.1f, -6.4f, "cell")]
    public void KnowsWhereEachLevelStarts(string scene, float x, float y, float z, string name)
    {
        var map = MapData.For(scene);
        Assert.Equal(name, map.Places[map.At(x, y, z)].Name);
    }

    [Fact]
    public void FloorsAboveEachOtherAreDifferentPlaces()
    {
        var map = MapData.For("Saloon");
        Assert.Equal("safe room", map.Places[map.At(12f, 0f, -9f)].Name);
        Assert.Equal("bedroom 3", map.Places[map.At(12f, 4.5f, -9f)].Name);
    }

    [Fact]
    public void NoTableForAnUnknownScene()
    {
        Assert.Null(MapData.For("BeneathLevel"));
        Assert.Null(MapData.For(null));
    }

    private static MapData.Map TwoRooms() => new(
        new MapData.Place[] { new("a", 0, 0, 0, 10, 3, 10, 5, 0, 5), new("b", 10, 0, 0, 20, 3, 10, 15, 0, 5) },
        new MapData.Way[] { new(0, 1, 10, 0, 5, 1) });

    [Fact]
    public void ADoorwayDoesNotFlipBetweenNames()
    {
        var map = TwoRooms();
        Assert.Equal(0, map.At(10.3f, 0, 5, 0));
        Assert.Equal(1, map.At(10.3f, 0, 5, 1));
        Assert.Equal(1, map.At(10.8f, 0, 5, 0));
    }

    [Fact]
    public void AWayLeadsThroughItsDoorOnly()
    {
        var map = TwoRooms();
        Assert.Equal(1, map.LeadsTo(0, 5, 0, 5, 1, 0, 8));
        Assert.Equal(0, map.LeadsTo(1, 15, 0, 5, -1, 0, 8));
        Assert.Equal(-1, map.LeadsTo(0, 5, 0, 5, -1, 0, 4));
        Assert.Equal(-1, map.LeadsTo(0, 5, 0, 2, 1, 0, 4)); // stops at the wall beside the door
    }
}
