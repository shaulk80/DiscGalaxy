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

    /// <summary>
    /// Spacing 40, way east: a mate 10 px off pushes sideways only, by 1.5 * (1 - 10 / 40). One south pushes north and
    /// one north pushes south; one a little off the line ahead pushes to the other side; one straight ahead sends this
    /// one left (north), one straight behind sends it right (south), so the two split. One 50 px away or on the same
    /// spot gives none.
    /// </summary>
    [Theory]
    [InlineData(0, 10, -1.125)]
    [InlineData(0, -10, 1.125)]
    [InlineData(8, -6, 1.125)]
    [InlineData(10, 0, -1.125)]
    [InlineData(-10, 0, 1.125)]
    [InlineData(50, 0, 0)]
    [InlineData(0, 0, 0)]
    public void A_mate_nearer_than_the_spacing_pushes_sideways_only(double x, double y, double expectedY)
    {
        var push = Steering.Aside(Vec2.Zero, East, [new Vec2(x, y)], 40);

        Assert.Equal(expectedY, push.Y, 9);
        Assert.Equal(0, push.X, 9);
    }

    /// <summary>
    /// A planet of radius 100 at (300, 0), from the origin with room for 150: a goal behind it is flown at past the planet, on the side
    /// where it is nearer; one in sight, or in front of the planet, is flown at straight.
    /// </summary>
    [Theory]
    [InlineData(600, 100, 1)]
    [InlineData(600, -100, -1)]
    [InlineData(600, 400, 0)]
    [InlineData(180, 0, 0)]
    public void The_way_leads_round_a_planet_in_between(double goalX, double goalY, int side)
    {
        var goal = new Vec2(goalX, goalY);
        var straight = goal * (1 / goal.Length);

        var way = Steering.Round(Vec2.Zero, straight, goal.Length, new Circle(new Vec2(300, 0), 100), 150, Vec2.Zero);

        // The line that passes 160 px from the middle: the room and the margin.
        Assert.Equal(side == 0 ? straight.Angle : side * Math.Asin(160.0 / 300), way.Angle, precision: 6);
        Assert.Equal(1, way.Length, precision: 6);
    }

    /// <summary>With the goal straight behind the planet both sides are as good, so the enemy keeps to the one it flies on, and does not swing between them.</summary>
    [Theory]
    [InlineData(50, 5, 1)]
    [InlineData(-50, 5, -1)]
    [InlineData(-50, -5, -1)]
    public void The_flight_so_far_decides_the_side_of_a_goal_straight_behind(double speedY, double goalY, int side)
    {
        var goal = new Vec2(600, goalY);

        var way = Steering.Round(Vec2.Zero, goal * (1 / goal.Length), goal.Length, new Circle(new Vec2(300, 0), 100), 150, new Vec2(100, speedY));

        Assert.Equal(side, Math.Sign(way.Y));
    }

    /// <summary>Nearer to the planet's middle than its room of 150, a way down becomes a slight climb, or on an attack no steeper than its aim; a way up, or one farther off, stays as it is.</summary>
    [Theory]
    [InlineData(-110, 0, null, 0.2)]
    [InlineData(-110, 1, null, 0.2)]
    [InlineData(-110, 1, 0.5, 0.2)]
    [InlineData(-110, 1, 0.0, 0)]
    [InlineData(-110, 1, -0.6, -0.6)]
    [InlineData(-110, -1, 0.5, 1)]
    [InlineData(-200, 1, null, -1)]
    public void Only_a_low_aim_leads_down_when_the_planet_is_too_near(double y, double wayY, double? aimClimb, double expectedClimb)
    {
        Vec2? aim = aimClimb is { } climb ? new Vec2(Math.Sqrt(1 - (climb * climb)), -climb) : null;
        var way = Steering.Level(new Vec2(0, y), new Vec2(1, wayY), aim, Vec2.Zero, 150);

        Assert.Equal(expectedClimb, -way.Y, precision: 6);
        Assert.Equal(1, way.X, precision: 6);
    }
}
