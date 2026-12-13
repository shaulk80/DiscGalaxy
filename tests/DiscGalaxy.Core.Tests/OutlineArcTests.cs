using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Parts of the <see cref="TestEnemies.Gunship"/>'s box (80 by 40 px around the origin, nose east) picked by angle
/// from its center (<see cref="OutlineArc"/>), as the shield's glow and its ripples use them.
/// </summary>
public class OutlineArcTests
{
    private static readonly Polygon Box = TestEnemies.Gunship.HullShape;

    /// <summary>The ray at the angle leaves the box on its front (x = 40), a side (y = ±20) or its back (x = -40).</summary>
    [Theory]
    [InlineData(0, 40, 0)]
    [InlineData(Math.PI / 2, 0, 20)]
    [InlineData(-Math.PI / 2, 0, -20)]
    [InlineData(Math.PI, -40, 0)]
    [InlineData(Math.PI / 4, 20, 20)]
    public void A_ray_from_the_center_meets_the_outline_where_it_leaves_the_box(double angle, double expectedX, double expectedY)
    {
        var point = OutlineArc.At(Box, angle);

        Assert.NotNull(point);
        Assert.Equal(expectedX, point.Value.X, 9);
        Assert.Equal(expectedY, point.Value.Y, 9);
    }

    [Fact]
    public void The_shielded_edge_runs_from_one_end_through_the_front_corners_to_the_other()
    {
        var edge = TestEnemies.Gunship.FrontShield!.Edge(Box);
        var end = 20 / Math.Tan(1);

        Assert.Equal(4, edge.Count);
        AssertNear(new Vec2(end, -20), edge[0]);
        AssertNear(new Vec2(40, -20), edge[1]);
        AssertNear(new Vec2(40, 20), edge[2]);
        AssertNear(new Vec2(end, 20), edge[3]);
    }

    [Theory]
    [InlineData(0.5, -0.5)]
    [InlineData(0.5, 0.5)]
    public void Angles_in_the_wrong_order_give_no_edge(double from, double to)
    {
        Assert.Empty(OutlineArc.Between(Box, from, to));
    }

    private static void AssertNear(Vec2 expected, Vec2 actual)
    {
        Assert.Equal(expected.X, actual.X, 9);
        Assert.Equal(expected.Y, actual.Y, 9);
    }
}
