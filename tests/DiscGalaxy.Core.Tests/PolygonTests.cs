using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>On the <see cref="TestHulls.Dart"/>: nose (20, 0), wing tips (-14, -12) and (-14, 12), tail notch (-8, 0).</summary>
public class PolygonTests
{
    private static readonly Polygon Dart = TestHulls.Shape(TestHulls.Dart);

    [Theory]
    [InlineData(0.0, 0.0, true)]
    [InlineData(19.0, 0.0, true)]
    [InlineData(21.0, 0.0, false)]
    [InlineData(-10.0, 0.0, false)]
    [InlineData(-12.0, 9.0, true)]
    [InlineData(0.0, 8.0, false)]
    public void Contains_points_inside_the_outline_and_not_in_its_tail_notch(double x, double y, bool expected)
    {
        Assert.Equal(expected, Dart.Contains(new Vec2(x, y)));
    }

    [Theory]
    [InlineData(30.0, 0.0, 20.0, 0.0)]
    [InlineData(-20.0, 20.0, -14.0, 12.0)]
    [InlineData(-11.0, 1.0, -9.0, 2.0)]
    public void Nearest_point_lies_on_the_outline(double x, double y, double expectedX, double expectedY)
    {
        var nearest = Dart.NearestPoint(new Vec2(x, y));

        Assert.Equal(expectedX, nearest.X, precision: 6);
        Assert.Equal(expectedY, nearest.Y, precision: 6);
    }

    [Fact]
    public void Area_and_reach_of_the_dart()
    {
        // Two triangles on the 28 px line from the notch to the nose, each 12 px high; the nose (20 px) is farther out than the wing tips (18.4 px).
        Assert.Equal(336, Dart.Area, precision: 6);
        Assert.Equal(20, Dart.Reach, precision: 6);
    }

    [Fact]
    public void Placed_turns_the_outline_with_the_heading_then_moves_it()
    {
        var placed = Dart.Placed(new Vec2(100, 50), Math.PI / 2);

        Assert.Equal(100, placed.Corners[0].X, precision: 6);
        Assert.Equal(70, placed.Corners[0].Y, precision: 6);
        Assert.Equal(112, placed.Corners[1].X, precision: 6);
        Assert.Equal(36, placed.Corners[1].Y, precision: 6);
    }
}
