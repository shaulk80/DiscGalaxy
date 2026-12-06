using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Steering pushes for an enemy at the origin whose straight way runs east.</summary>
public class SteeringTests
{
    private static readonly Vec2 East = new(1, 0);

    /// <summary>
    /// Way 200 px long, obstacles of radius 20 with 10 px clearance (room 30). One a little south of the way pushes
    /// north (negative y), one a little north pushes south, one dead ahead pushes to the right of the way (south);
    /// one clear of the way, behind, or beyond the way's end gives no push.
    /// </summary>
    [Theory]
    [InlineData(100, 10, -1)]
    [InlineData(100, -10, 1)]
    [InlineData(100, 0, 1)]
    [InlineData(100, 40, 0)]
    [InlineData(-50, 0, 0)]
    [InlineData(300, 0, 0)]
    public void An_obstacle_on_the_way_pushes_to_the_side_away_from_it(double x, double y, int pushSign)
    {
        var push = Steering.Avoid(Vec2.Zero, East, 200, [new Circle(new Vec2(x, y), 20)], 10);

        Assert.Equal(pushSign, Math.Sign(Math.Round(push.Y, 9)));
        Assert.Equal(0, push.X, 9);
    }

    /// <summary>The obstacle 100 px ahead with room 30 of a way 200 px long: 2 * (1 - 100 / 230).</summary>
    [Fact]
    public void A_nearer_obstacle_pushes_harder_and_the_nearest_one_decides()
    {
        Circle[] obstacles = [new Circle(new Vec2(150, -10), 20), new Circle(new Vec2(100, 10), 20)];

        var push = Steering.Avoid(Vec2.Zero, East, 200, obstacles, 10);

        Assert.Equal(-2 * (1 - (100.0 / 230)), push.Y, 9);
    }

    /// <summary>Already 20 px from the center of an obstacle behind it, with room 30: pushed straight out by 2 * (1 - 20 / 30).</summary>
    [Fact]
    public void An_obstacle_already_too_near_pushes_straight_away_even_from_behind()
    {
        var push = Steering.Avoid(Vec2.Zero, East, 200, [new Circle(new Vec2(-20, 0), 20)], 10);

        Assert.Equal(2 * (1 - (20.0 / 30)), push.X, 9);
        Assert.Equal(0, push.Y, 9);
    }

    /// <summary>Spacing 40: a neighbor 10 px east pushes west by 1.5 * (1 - 10 / 40); one 50 px away or on the same spot gives none.</summary>
    [Theory]
    [InlineData(10, -1.125)]
    [InlineData(50, 0)]
    [InlineData(0, 0)]
    public void Another_enemy_nearer_than_the_spacing_pushes_away(double x, double expectedX)
    {
        var push = Steering.Apart(Vec2.Zero, [new Vec2(x, 0)], 40);

        Assert.Equal(expectedX, push.X, 9);
        Assert.Equal(0, push.Y, 9);
    }
}
