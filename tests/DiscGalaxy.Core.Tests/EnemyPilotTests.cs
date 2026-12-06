using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The <see cref="TestEnemies.Fighter"/> at the origin, nose east, steering toward the player's ship.</summary>
public class EnemyPilotTests
{
    private static ShipState ShipAt(double x, double y, double velocityY = 0)
    {
        return new ShipState(new Vec2(x, y), new Vec2(0, velocityY), 0);
    }

    /// <summary>Far ahead it thrusts; near and closing it brakes; behind it turns first; to the right (south) it turns clockwise.</summary>
    [Theory]
    [InlineData(400, 0, 0, 1, 0, 0)]
    [InlineData(50, 0, 30, 0, 1, 0)]
    [InlineData(50, 0, 0, 0, 0, 0)]
    [InlineData(-400, 1, 0, 0, 0, 1)]
    [InlineData(0, 400, 0, 0, 0, 1)]
    [InlineData(0, -400, 0, 0, 0, -1)]
    public void The_pilot_turns_onto_the_ship_and_closes_to_its_keep_distance(
        double shipX, double shipY, double enemySpeed, double thrust, double brake, int turnSign)
    {
        var enemy = TestEnemies.At(Vec2.Zero, 0, new Vec2(enemySpeed, 0));

        var input = EnemyPilot.Steer(enemy, ShipAt(shipX, shipY), 0.1);

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(brake, input.Brake);
        Assert.Equal(turnSign, Math.Sign(input.Turn));
    }

    [Fact]
    public void A_small_gap_is_turned_in_one_step_without_swinging_past()
    {
        var enemy = TestEnemies.At(Vec2.Zero, 0);
        var ship = ShipAt(400, 400 * Math.Tan(0.05));

        var input = EnemyPilot.Steer(enemy, ship, 0.1);

        Assert.Equal(0.25, input.Turn, 9);
    }

    /// <summary>At 400 px a round flies 0.8 s, in which the ship moves 80 px south.</summary>
    [Fact]
    public void The_lead_point_is_where_a_round_would_meet_the_moving_ship()
    {
        var enemy = TestEnemies.At(Vec2.Zero, 0);

        var lead = EnemyPilot.LeadPoint(enemy, ShipAt(400, 0, 100));

        Assert.Equal(400, lead.X, 9);
        Assert.Equal(80, lead.Y, 9);
    }

    [Theory]
    [InlineData(400, 0, true)]
    [InlineData(600, 0, false)]
    [InlineData(400, 100, false)]
    [InlineData(-400, 0, false)]
    public void The_gun_winds_up_only_with_the_ship_in_range_and_in_the_cone(double shipX, double shipY, bool expected)
    {
        var enemy = TestEnemies.At(Vec2.Zero, 0);

        Assert.Equal(expected, EnemyPilot.InReach(enemy, ShipAt(shipX, shipY)));
    }
}
