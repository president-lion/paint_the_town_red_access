using PaintTheTownRedAccess;
using Xunit;
using P = PaintTheTownRedAccess.Corridor.P;
using Portal = PaintTheTownRedAccess.Corridor.Portal;

public class CorridorTests
{
    private static float Heading(P from, P to) => MathF.Atan2(to.X - from.X, to.Z - from.Z) * 180f / MathF.PI;

    [Fact]
    public void Same_triangle_goes_straight_to_the_end()
    {
        var pts = Corridor.Pull(new P(0, 0, 0), new P(3, 0, 4), Array.Empty<Portal>());
        Assert.Equal(new P(0, 0, 0), pts[0]);
        Assert.Equal(new P(3, 0, 4), pts[^1]);
        Assert.Equal(5f, Corridor.Length(pts), 3);
    }

    // The arena, 2026-12-20 23:16:10: baton 3 m away at (5.8, 13.5), player at (8.4, 12.1), two big floor
    // triangles whose centres are far off to one side. The route must head for the baton.
    [Fact]
    public void Big_triangles_do_not_pull_the_route_to_their_centres()
    {
        var start = new P(8.4f, 0, 12.1f);
        var end = new P(5.8f, 0, 13.5f);
        var portal = new Portal(new P(7, 0, 0), new P(7, 0, 40), new P(25, 0, 14));
        var pts = Corridor.Pull(start, end, new[] { portal });
        Assert.Equal(Heading(start, end), Heading(start, pts[1]), 1);
        Assert.Equal(2.953f, Corridor.Length(pts), 2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Goes_round_the_end_of_a_wall_either_way_the_portal_is_given(bool swapped)
    {
        // Wall along z = 0 from x = 0 to the left; gap from x = 0 to x = 10.
        P a = new(0, 0, 0), b = new(10, 0, 0);
        var portal = swapped ? new Portal(b, a, new P(2, 0, -3)) : new Portal(a, b, new P(2, 0, -3));
        var pts = Corridor.Pull(new P(-5, 0, -5), new P(-5, 0, 5), new[] { portal });
        var corner = pts.MaxBy(p => p.X);
        Assert.InRange(corner.X, 0f, Corridor.Inset + 0.01f);
        Assert.Equal(0f, corner.Z, 3);
    }

    [Fact]
    public void Heights_come_from_the_floor_edges_not_a_straight_line()
    {
        // Flat for 5 m, then a ramp up 2 m over the next 5.
        var portals = new[] { new Portal(new P(-1, 0, 5), new P(1, 0, 5), new P(0, 0, 3)) };
        var pts = Corridor.Pull(new P(0, 0, 0), new P(0, 2, 10), portals);
        foreach (var p in pts) Assert.Equal(p.Z <= 5 ? 0f : (p.Z - 5) * 0.4f, p.Y, 2);
    }

    [Fact]
    public void Points_are_close_together()
    {
        var pts = Corridor.Pull(new P(0, 0, 0), new P(0, 0, 30), Array.Empty<Portal>());
        for (var i = 1; i < pts.Count; i++) Assert.True(pts[i].Z - pts[i - 1].Z <= Corridor.Spacing + 0.001f);
    }

    [Fact]
    public void A_link_point_is_passed_through()
    {
        var at = new P(4, 1, 4);
        var pts = Corridor.Pull(new P(0, 0, 0), new P(0, 0, 8), new[] { new Portal(at, at, new P(0, 0, 0)) });
        Assert.Contains(at, pts);
    }

    [Fact]
    public void No_other_way_through_random_corridors_is_shorter()
    {
        var rnd = new Random(5);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        for (var run = 0; run < 300; run++)
        {
            // A winding strip: each portal further along z, any place and width across x.
            var n = rnd.Next(1, 9);
            var portals = new List<Portal>();
            for (var i = 0; i < n; i++)
            {
                float x = R(-8, 8), w = R(0.8f, 12);
                P l = new(x, 0, i * 2 + 2 + R(-0.4f, 0.4f)), r = new(x + w, 0, i * 2 + 2 + R(-0.4f, 0.4f));
                var from = new P(x + w / 2, 0, i * 2 + 0.6f);
                portals.Add(rnd.Next(2) == 0 ? new Portal(l, r, from) : new Portal(r, l, from));
            }
            P start = new(R(-8, 8), 0, 0), end = new(R(-8, 8), 0, n * 2 + 2);
            var got = Corridor.Pull(start, end, portals);
            var length = Corridor.Length(got);

            // Shortest by dynamic programming over 61 places on each (inset) portal.
            var prev = new List<(P At, float Cost)> { (start, 0) };
            foreach (var q in portals)
            {
                var (a, b) = Corridor.Narrow(q);
                var next = new List<(P, float)>();
                for (var k = 0; k <= 60; k++)
                {
                    var at = Corridor.Lerp(a, b, k / 60f);
                    next.Add((at, prev.Min(v => v.Cost + Corridor.Flat(v.At, at))));
                }
                prev = next;
            }
            var best = prev.Min(v => v.Cost + Corridor.Flat(v.At, end));
            Assert.True(MathF.Abs(length - best) < 0.05f, $"run {run}: {length} against {best}");
        }
    }
}
