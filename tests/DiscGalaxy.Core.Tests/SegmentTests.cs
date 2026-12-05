using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The segment from (0, 0) to (100, 0) against circles along and beside it.</summary>
public class SegmentTests
{
    private static readonly Segment East = new(Vec2.Zero, new Vec2(100, 0));

    [Theory]
    [InlineData(50, 0, 10, 0.4)]
    [InlineData(105, 0, 10, 0.95)]
    [InlineData(50, 6, 10, 0.42)]
    [InlineData(0, 0, 5, 0.0)]
    [InlineData(20, 0, 30, 0.0)]
    public void A_segment_enters_a_circle_in_its_way_at_the_first_crossing(double x, double y, double radius, double expected)
    {
        var fraction = East.EntersAt(new Circle(new Vec2(x, y), radius));

        Assert.NotNull(fraction);
        Assert.Equal(expected, fraction.Value, 6);
    }

    [Theory]
    [InlineData(50, 20, 10)]
    [InlineData(200, 0, 10)]
    [InlineData(-50, 0, 10)]
    public void A_segment_misses_a_circle_beside_before_or_behind_it(double x, double y, double radius)
    {
        Assert.Null(East.EntersAt(new Circle(new Vec2(x, y), radius)));
    }

    [Theory]
    [InlineData(0, 50, 0.5)]
    [InlineData(20, 50, 0.7)]
    [InlineData(200, 50, 0.0)]
    public void A_segment_leaves_a_circle_it_starts_in_where_it_crosses_the_edge(double x, double radius, double expected)
    {
        var fraction = East.LeavesAt(new Circle(new Vec2(x, 0), radius));

        Assert.NotNull(fraction);
        Assert.Equal(expected, fraction.Value, 6);
    }

    [Fact]
    public void A_segment_wholly_inside_a_circle_does_not_leave_it()
    {
        Assert.Null(East.LeavesAt(new Circle(new Vec2(50, 0), 200)));
    }

    [Theory]
    [InlineData(50, 30, 50, 0)]
    [InlineData(-20, 5, 0, 0)]
    [InlineData(130, -5, 100, 0)]
    public void The_nearest_point_lies_on_the_segment(double x, double y, double expectedX, double expectedY)
    {
        Assert.Equal(new Vec2(expectedX, expectedY), East.NearestPoint(new Vec2(x, y)));
    }

    [Fact]
    public void A_segment_without_length_is_its_point_and_is_entered_only_from_inside()
    {
        var point = new Segment(new Vec2(10, 0), new Vec2(10, 0));

        Assert.Equal(new Vec2(10, 0), point.NearestPoint(new Vec2(50, 50)));
        Assert.Null(point.EntersAt(new Circle(new Vec2(20, 0), 5)));
        Assert.Equal(0, point.EntersAt(new Circle(new Vec2(12, 0), 5)));
    }

    [Theory]
    [InlineData(50, 0, 0.4)]
    [InlineData(50, 5, 0.45)]
    [InlineData(105, 0, 0.95)]
    [InlineData(5, 0, 0.0)]
    public void A_segment_meets_a_hull_in_its_way_at_its_first_edge(double x, double y, double expected)
    {
        // The diamond reaches 10 px along each axis from its center.
        var hull = TestHulls.Shape(TestHulls.Diamond).Placed(new Vec2(x, y), 0);

        var fraction = East.EntersAt(hull);

        Assert.NotNull(fraction);
        Assert.Equal(expected, fraction.Value, 6);
    }

    [Theory]
    [InlineData(50, 11)]
    [InlineData(120, 0)]
    [InlineData(-20, 0)]
    public void A_segment_misses_a_hull_beside_before_or_behind_it(double x, double y)
    {
        var hull = TestHulls.Shape(TestHulls.Diamond).Placed(new Vec2(x, y), 0);

        Assert.Null(East.EntersAt(hull));
    }
}
