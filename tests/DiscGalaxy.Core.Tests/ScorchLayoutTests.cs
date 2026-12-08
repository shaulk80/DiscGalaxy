using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ScorchLayoutTests
{
    public static TheoryData<string> Hulls => ["dart", "diamond", "round", "gunship"];

    [Theory]
    [MemberData(nameof(Hulls))]
    public void Marks_lie_wholly_inside_the_hull_and_apart(string name)
    {
        var hull = Hull(name);

        var marks = ScorchLayout.For(hull);

        Assert.NotEmpty(marks);
        Assert.All(marks, mark => Assert.True(hull.Contains(mark.Center) && (hull.NearestPoint(mark.Center) - mark.Center).Length >= mark.Radius, $"{mark} reaches past the outline"));
        Assert.All(marks, mark => Assert.All(marks.Where(other => other != mark), other => Assert.True((other.Center - mark.Center).Length >= 2 * mark.Radius)));
    }

    [Fact]
    public void Every_hull_in_the_game_data_gets_all_four_marks()
    {
        var drones = GameDataFiles.Arena().Drones.Select(drone => Polygon.Round(drone.Radius, 64));
        var enemies = GameDataFiles.Enemies().Enemies.Select(kind => kind.HullShape);
        Polygon[] hulls = [GameDataFiles.Ship().HullShape, .. enemies, .. drones];

        Assert.All(hulls, hull => Assert.Equal(ScorchLayout.DefaultCount, ScorchLayout.For(hull).Count));
    }

    [Fact]
    public void Four_marks_show_one_by_one_as_the_hull_falls_by_fifths()
    {
        var marks = ScorchLayout.For(Hull("gunship"));

        Assert.Equal([0.8, 0.6, 0.4, 0.2], marks.Select(mark => Math.Round(mark.ShowsBelow, 6)));
    }

    [Fact]
    public void A_hull_scaled_up_gets_the_same_marks_scaled_up()
    {
        var small = ScorchLayout.For(Polygon.Round(1, 64));
        var large = ScorchLayout.For(Polygon.Round(40, 64));

        Assert.Equal(small.Count, large.Count);
        Assert.All(small.Zip(large), pair => Assert.True((pair.First.Center * 40 - pair.Second.Center).Length < 1e-6 && Math.Abs((pair.First.Radius * 40) - pair.Second.Radius) < 1e-6));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void No_marks_asked_gives_none(int count)
    {
        Assert.Empty(ScorchLayout.For(Hull("gunship"), count));
    }

    [Fact]
    public void A_round_outline_reaches_its_radius_on_both_axes()
    {
        var round = Polygon.Round(32, 64);

        Assert.Equal(32, round.Corners.Max(corner => corner.X), precision: 6);
        Assert.Equal(-32, round.Corners.Min(corner => corner.Y), precision: 6);
        Assert.Equal(32, round.Reach, precision: 6);
    }

    private static Polygon Hull(string name)
    {
        return name switch
        {
            "dart" => TestHulls.Shape(TestHulls.Dart),
            "diamond" => TestHulls.Shape(TestHulls.Diamond),
            "round" => Polygon.Round(32, 64),
            _ => new Polygon([new(110, 0), new(70, -36), new(20, -44), new(-60, -64), new(-84, -32), new(-84, 32), new(-60, 64), new(20, 44), new(70, 36)]),
        };
    }
}
