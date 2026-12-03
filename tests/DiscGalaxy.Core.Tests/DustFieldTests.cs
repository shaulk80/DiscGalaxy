using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class DustFieldTests
{
    private static readonly DustLayout Layout = new(CellSize: 100, PointsPerCell: 3, Seed: 7);

    [Theory]
    [InlineData(50.0, 50.0, 10.0, 1)]
    [InlineData(0.0, 0.0, 10.0, 4)]
    [InlineData(50.0, 50.0, 100.0, 9)]
    [InlineData(-999_999_950.0, 300_000_050.0, 10.0, 1)]
    public void Each_touched_cell_gives_its_points(double centerX, double centerY, double halfSize, int expectedCells)
    {
        var points = DustField.PointsAround(new Vec2(centerX, centerY), halfSize, Layout);

        Assert.Equal(expectedCells * Layout.PointsPerCell, points.Count);
    }

    [Fact]
    public void The_same_place_always_gets_the_same_points()
    {
        var first = DustField.PointsAround(new Vec2(-250, 830), 300, Layout);
        var second = DustField.PointsAround(new Vec2(-250, 830), 300, Layout);

        Assert.Equal(first, second);
    }

    [Fact]
    public void A_point_stays_put_when_the_view_moves()
    {
        var before = DustField.PointsAround(new Vec2(50, 50), 10, Layout);
        var after = DustField.PointsAround(new Vec2(50, 50), 500, Layout);

        Assert.All(before, point => Assert.Contains(point, after));
    }

    [Fact]
    public void Points_lie_inside_their_cell_and_differ_between_cells_and_seeds()
    {
        var cell = DustField.PointsAround(new Vec2(150, -50), 10, Layout);
        var neighbor = DustField.PointsAround(new Vec2(250, -50), 10, Layout);
        var otherSeed = DustField.PointsAround(new Vec2(150, -50), 10, Layout with { Seed = 8 });

        Assert.All(cell, point => Assert.InRange(point.X, 100, 200));
        Assert.All(cell, point => Assert.InRange(point.Y, -100, 0));
        Assert.NotEqual(cell.Select(point => point.X - 100), neighbor.Select(point => point.X - 200));
        Assert.NotEqual(cell, otherSeed);
    }
}
