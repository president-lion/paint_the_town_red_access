using PaintTheTownRedAccess;
using Xunit;

public class WayFinderTests
{
    private const int N = 144; // 2.5 degrees each

    private static float[] Ring(float all, params (int From, int To, float Dist)[] arcs)
    {
        var d = Enumerable.Repeat(all, N).ToArray();
        foreach (var (from, to, dist) in arcs)
            for (var i = from; i <= to; i++) d[((i % N) + N) % N] = dist;
        return d;
    }

    [Fact]
    public void Closed_in_has_no_ways() => Assert.Empty(WayFinder.Find(Ring(1f), 3f));

    [Fact]
    public void A_doorway_is_one_narrow_way_aimed_at_its_middle()
    {
        var w = Assert.Single(WayFinder.Find(Ring(2f, (34, 38, 9f)), 3f));
        Assert.Equal(36, w.Ray);
        Assert.Equal(9f, w.Dist);
        Assert.True(w.Narrow);
    }

    [Fact]
    public void A_way_across_north_is_not_split()
    {
        var w = Assert.Single(WayFinder.Find(Ring(2f, (-4, 4, 12f)), 3f));
        Assert.Equal(0, w.Ray);
        Assert.False(w.Narrow);
    }

    [Fact]
    public void Farthest_comes_first()
    {
        var ways = WayFinder.Find(Ring(1f, (0, 6, 5f), (72, 78, 20f)), 3f);
        Assert.Equal(new[] { 20f, 5f }, ways.Select(w => w.Dist));
    }

    [Fact]
    public void Two_doors_side_by_side_are_two_ways()
    {
        // 15 degrees apart with a wall between.
        var ways = WayFinder.Find(Ring(2f, (30, 33, 10f), (37, 40, 7f)), 3f);
        Assert.Equal(2, ways.Count);
    }

    [Fact]
    public void A_bump_inside_one_wide_way_is_not_a_second_way()
    {
        var ways = WayFinder.Find(Ring(1f, (20, 36, 10f), (26, 28, 11f)), 3f);
        Assert.Single(ways);
    }

    [Fact]
    public void A_room_with_a_door_in_its_wall_offers_the_door()
    {
        // A 6 m room all round, one doorway leading 15 m on.
        var ways = WayFinder.Find(Ring(6f, (70, 73, 15f)), 3f);
        Assert.Equal(15f, ways[0].Dist);
        Assert.InRange(ways[0].Ray, 70, 73);
    }

    [Fact]
    public void Ground_not_walked_is_unexplored_and_walked_ground_is_not()
    {
        var t = new WayFinder.Trail();
        for (var z = 0f; z <= 12f; z += 0.5f) t.Mark(0f, 1f, z);
        Assert.False(t.Unexplored(0f, 1f, 0f, 0f, 1f, 12f));  // the way walked
        Assert.True(t.Unexplored(0f, 1f, 0f, 1f, 0f, 12f));   // off to the side
        Assert.True(t.Unexplored(0f, 1f, 0f, 0f, 1f, 30f));   // the same way, but much farther
    }

    [Fact]
    public void Another_floor_is_new_ground()
    {
        var t = new WayFinder.Trail();
        t.Mark(0f, 1f, 0f);
        Assert.True(t.Been(1f, 1.5f, 1f));
        Assert.False(t.Been(1f, 5f, 1f));
        t.Clear();
        Assert.False(t.Been(1f, 1.5f, 1f));
    }

    [Theory]
    [InlineData(0f, "north, 0 degrees")]
    [InlineData(359.7f, "north, 0 degrees")]
    [InlineData(47f, "north east, 47 degrees")]
    [InlineData(189f, "south, 189 degrees")]
    [InlineData(-90f, "west, 270 degrees")]
    public void Compass_words(float yaw, string words) => Assert.Equal(words, Spatial.Compass(yaw));

    [Theory]
    [InlineData(40f, 50f, 1)]
    [InlineData(50f, 40f, 1)]
    [InlineData(355f, 3f, 0)]
    [InlineData(3f, 355f, 0)]
    [InlineData(45f, 47f, -1)]   // left it, already marked on arrival
    [InlineData(43f, 45f, 1)]
    [InlineData(10f, 20f, -1)]
    [InlineData(178f, 181f, 4)]
    public void Compass_points_are_marked_once_as_they_pass(float from, float to, int point) =>
        Assert.Equal(point, Spatial.Crossed(from, to));
}
