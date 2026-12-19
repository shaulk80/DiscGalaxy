using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The <see cref="TestEnemies.Fighter"/> at the origin, nose east, steered by the part of its phase.</summary>
public class EnemyPilotTests
{
    private static ShipState ShipAt(double x, double y, double velocityY = 0)
    {
        return new ShipState(new Vec2(x, y), new Vec2(0, velocityY), 0);
    }

    private static ShipInput Steer(Enemy enemy, ShipState ship)
    {
        return Steer(enemy, TestEnemies.Alone(enemy, ship, TestArenas.Open));
    }

    private static ShipInput Steer(Enemy enemy, Surroundings around)
    {
        return enemy.Kind.Behavior.Steer(enemy, around, 0.1);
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
        var enemy = TestEnemies.At(new Vec2(x, 0), Math.PI / 4, new Vec2(velocityX, 0), TestEnemies.InPhase("regroup"));

        var input = Steer(enemy, ShipAt(0, 0));

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(brake, input.Brake);
        Assert.True(input.Turn < 0, $"{input.Turn}");
    }

    /// <summary>
    /// At 400 px a round flies 0.8 s, in which the ship moves 80 px south and the round drifts with the enemy's own 50
    /// px/s south by 40. An enemy that leads less counts a share of the ship's motion, but its own in full.
    /// </summary>
    [Theory]
    [InlineData(1, 0, 80)]
    [InlineData(0.5, 0, 40)]
    [InlineData(0, 0, 0)]
    [InlineData(1, 50, 40)]
    [InlineData(0, 50, -40)]
    public void The_lead_point_is_where_a_round_would_meet_the_moving_ship_by_the_share_it_leads(double aimLead, double ownVelocityY, double expectedY)
    {
        var enemy = TestEnemies.At(Vec2.Zero, 0, new Vec2(0, ownVelocityY)) with { Kind = TestEnemies.Fighter with { AimLead = aimLead } };

        var lead = EnemyPilot.LeadPoint(enemy, ShipAt(400, 0, 100));

        Assert.Equal(400, lead.X, 9);
        Assert.Equal(expectedY, lead.Y, 9);
    }

    [Theory]
    [InlineData(400, 0, "run-in", true)]
    [InlineData(600, 0, "run-in", false)]
    [InlineData(400, 100, "run-in", false)]
    [InlineData(-400, 0, "run-in", false)]
    [InlineData(400, 0, "break-away", false)]
    [InlineData(400, 0, "regroup", false)]
    [InlineData(400, 0, "flank", false)]
    public void The_gun_winds_up_only_in_a_run_in_with_the_ship_in_range_and_in_the_cone(double shipX, double shipY, string phase, bool expected)
    {
        var enemy = TestEnemies.At(Vec2.Zero, 0, phase: TestEnemies.InPhase(phase));

        Assert.Equal(expected, enemy.Kind.Behavior.MayFire(enemy, ShipAt(shipX, shipY)));
    }

    /// <summary>
    /// In a run-in at a ship 1000 px east, a gunship 30 px ahead and 5 px south flies through (decision 0025): the
    /// way stays straight and the fighter thrusts. A swarm mate on the same spot, nearer than the spacing of 40, only
    /// pushes it sideways, north, away from the mate, and never brakes it.
    /// </summary>
    [Theory]
    [InlineData("gunship", 0)]
    [InlineData("fighter", -1)]
    public void A_run_in_flies_through_other_enemies_and_slides_aside_from_its_mates(string other, int turnSign)
    {
        var fighter = TestEnemies.At(Vec2.Zero, 0);
        var position = new ShipState(new Vec2(30, 5), Vec2.Zero, 0);
        var ahead = other == "gunship" ? TestEnemies.GunshipAtOrigin() with { Motion = position } : TestEnemies.At(position.Position, 0);

        var input = Steer(fighter, new Surroundings(ShipAt(1000, 0), [fighter, ahead], 0, TestArenas.Open, 0));

        Assert.Equal(turnSign, Math.Sign(input.Turn));
        Assert.Equal(1, input.Thrust);
    }

    /// <summary>
    /// Holding at the gathering point (300 px west of the ship, which faces east) with its nose east, the fighter
    /// strafes off a mate 20 px away: one to its right (south) or straight ahead sends it left, one to its left or
    /// straight behind sends it right; with no mate within the spacing of 40 it does not strafe.
    /// </summary>
    [Theory]
    [InlineData(0, 20, -1)]
    [InlineData(20, 0, -1)]
    [InlineData(0, -20, 1)]
    [InlineData(-20, 0, 1)]
    [InlineData(0, 60, 0)]
    public void Holding_at_the_gathering_point_it_strafes_off_a_mate_too_near(double mateX, double mateY, int strafeSign)
    {
        var holding = TestEnemies.InPhase("regroup");
        var fighter = TestEnemies.At(new Vec2(-300, 0), 0, phase: holding);
        var mate = TestEnemies.At(new Vec2(-300 + mateX, mateY), 0, phase: holding);

        var input = Steer(fighter, new Surroundings(ShipAt(0, 0), [fighter, mate], 0, TestArenas.Open, 0));

        Assert.Equal(strafeSign, Math.Sign(input.Strafe));
    }
}
