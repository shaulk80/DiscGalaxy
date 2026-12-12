using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The <see cref="TestEnemies.Fighter"/> at the origin, nose east, steered by its pass phase.</summary>
public class EnemyPilotTests
{
    private static ShipState ShipAt(double x, double y, double velocityY = 0)
    {
        return new ShipState(new Vec2(x, y), new Vec2(0, velocityY), 0);
    }

    private static ShipInput Steer(Enemy enemy, ShipState ship)
    {
        return EnemyPilot.Steer(enemy, TestEnemies.Passes, TestEnemies.Alone(enemy, ship, TestArenas.Open), 0.1);
    }

    /// <summary>In a run-in: ahead it thrusts; behind it brakes and turns first; to the right (south) it turns clockwise.</summary>
    [Theory]
    [InlineData(400, 0, 1, 0)]
    [InlineData(-400, 1, 0, 1)]
    [InlineData(300, 300, 1, 1)]
    [InlineData(300, -300, 1, -1)]
    public void A_run_in_turns_onto_the_ship_thrusts_while_it_is_ahead_and_brakes_while_it_turns_around(double shipX, double shipY, double thrust, int turnSign)
    {
        var input = Steer(TestEnemies.At(Vec2.Zero, 0), ShipAt(shipX, shipY));

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(1 - thrust, input.Brake);
        Assert.Equal(turnSign, Math.Sign(input.Turn));
    }

    [Fact]
    public void A_small_gap_is_turned_in_one_step_without_swinging_past()
    {
        var input = Steer(TestEnemies.At(Vec2.Zero, 0), ShipAt(400, 400 * Math.Tan(0.05)));

        Assert.Equal(0.25, input.Turn, 9);
    }

    /// <summary>
    /// The ship at the origin faces east, so the gathering point is 300 px west. Near it, the fighter stops
    /// thrusting, turns its nose east with the ship's and brakes while it closes in; far from it, it flies there.
    /// </summary>
    [Theory]
    [InlineData(-290, -50, 0, 1)]
    [InlineData(-290, 50, 0, 0)]
    [InlineData(-500, 0, 1, 0)]
    public void At_the_gathering_point_it_holds_and_faces_where_the_ship_faces(double x, double velocityX, double thrust, double brake)
    {
        var enemy = TestEnemies.At(new Vec2(x, 0), Math.PI / 4, new Vec2(velocityX, 0), PassState.Begin(PassPhase.Regroup, 0));

        var input = Steer(enemy, ShipAt(0, 0));

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(brake, input.Brake);
        Assert.True(input.Turn < 0, $"{input.Turn}");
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
    [InlineData(400, 0, PassPhase.RunIn, true)]
    [InlineData(600, 0, PassPhase.RunIn, false)]
    [InlineData(400, 100, PassPhase.RunIn, false)]
    [InlineData(-400, 0, PassPhase.RunIn, false)]
    [InlineData(400, 0, PassPhase.BreakAway, false)]
    [InlineData(400, 0, PassPhase.Regroup, false)]
    [InlineData(400, 0, PassPhase.SwingOut, false)]
    public void The_gun_winds_up_only_in_a_run_in_with_the_ship_in_range_and_in_the_cone(double shipX, double shipY, PassPhase phase, bool expected)
    {
        var enemy = TestEnemies.At(Vec2.Zero, 0, pass: PassState.Begin(phase, 0));

        Assert.Equal(expected, TestEnemies.Passes.MayFire(enemy, ShipAt(shipX, shipY)));
    }

    /// <summary>
    /// In a run-in at a ship 1000 px east, a gunship 80 px ahead and 5 px south (hull circle 44.7 px, grown by the
    /// fighter's 10 and its 20 px clearance) bends the way north, counterclockwise; a swarm mate on the same spot, 80 px
    /// off with spacing 40, leaves the way straight.
    /// </summary>
    [Theory]
    [InlineData("gunship", -1)]
    [InlineData("fighter", 0)]
    public void A_run_in_steers_around_other_kinds_of_enemy_but_not_around_its_swarm(string other, int turnSign)
    {
        var fighter = TestEnemies.At(Vec2.Zero, 0);
        var position = new ShipState(new Vec2(80, 5), Vec2.Zero, 0);
        var ahead = other == "gunship" ? TestEnemies.GunshipAtOrigin() with { Motion = position } : TestEnemies.At(position.Position, 0);

        var input = EnemyPilot.Steer(fighter, TestEnemies.Passes, new Surroundings(ShipAt(1000, 0), [fighter, ahead], 0, TestArenas.Open, 0), 0.1);

        Assert.Equal(turnSign, Math.Sign(input.Turn));
    }
}
