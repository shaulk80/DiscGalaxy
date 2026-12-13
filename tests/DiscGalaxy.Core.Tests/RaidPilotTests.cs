using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Raider"/> at the origin, nose east, steered by its raid (hold distance 300 px, the hold
/// point counts as reached within 30 px) against a ship, in steps of 0.1 s.
/// </summary>
public class RaidPilotTests
{
    private static ShipInput Steer(RaidPhase phase, Vec2 velocity, ShipState ship, double heading = 0)
    {
        var raider = TestEnemies.RaiderAt(Vec2.Zero, heading, velocity, new RaidState(phase, 0));
        return RaidPilot.Steer(raider, TestEnemies.Raid, TestEnemies.Alone(raider, ship, TestArenas.Open), 0.1);
    }

    private static ShipState ShipAt(double x, double y, double velocityY = 0, double velocityX = 0)
    {
        return new ShipState(new Vec2(x, y), new Vec2(velocityX, velocityY), 0);
    }

    /// <summary>
    /// Holding, regrouping or retreating, it flies to the hold point: from 600 px it closes in; from 300 px it holds and
    /// brakes off any closing speed (10 px short of it); from 100 px the hold point is behind it, so it brakes and turns
    /// around.
    /// </summary>
    [Theory]
    [InlineData(RaidPhase.Hold, 600, 0, 1, 0)]
    [InlineData(RaidPhase.Regroup, 600, 0, 1, 0)]
    [InlineData(RaidPhase.Hold, 300, 0, 0, 0)]
    [InlineData(RaidPhase.Hold, 310, 50, 0, 1)]
    [InlineData(RaidPhase.Retreat, 100, 0, 0, 1)]
    public void Holding_or_retreating_it_flies_to_the_hold_distance(RaidPhase phase, double shipX, double speed, double thrust, double brake)
    {
        var input = Steer(phase, new Vec2(speed, 0), ShipAt(shipX, 0));

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(brake, input.Brake);
    }

    /// <summary>At the hold point with the ship off to its side, it turns its nose toward the ship at its full rate.</summary>
    [Theory]
    [InlineData(300, 1)]
    [InlineData(-300, -1)]
    public void At_the_hold_point_it_turns_its_nose_onto_the_ship(double shipY, double turn)
    {
        var input = Steer(RaidPhase.Hold, Vec2.Zero, ShipAt(0, shipY));

        Assert.Equal(turn, input.Turn);
    }

    /// <summary>Signaling, it turns onto the ship; rushing, it thrusts at full and turns onto where it meets a ship moving south.</summary>
    [Theory]
    [InlineData(RaidPhase.Signal, 0, 300, 0, 1)]
    [InlineData(RaidPhase.Rush, 0, 0, 1, 0)]
    [InlineData(RaidPhase.Rush, 200, 0, 1, 1)]
    public void It_signals_then_rushes_at_the_lead_point(RaidPhase phase, double shipVelocityY, double shipY, double thrust, double turn)
    {
        var input = Steer(phase, Vec2.Zero, ShipAt(300, shipY, shipVelocityY));

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(turn, input.Turn);
    }

    /// <summary>
    /// Signaling with the ship 300 px ahead, or holding at its point 300 px off it, it keeps pace: it thrusts while
    /// the ship draws away (east at 100 px/s), brakes while it closes in (the raider east at 100 px/s), and does
    /// neither with no speed between them. With its nose away from the ship (west) it brakes instead of thrusting.
    /// </summary>
    [Theory]
    [InlineData(RaidPhase.Signal, 0, 100, 0, 1, 0)]
    [InlineData(RaidPhase.Signal, 100, 0, 0, 0, 1)]
    [InlineData(RaidPhase.Signal, 0, 0, 0, 0, 0)]
    [InlineData(RaidPhase.Hold, 0, 100, 0, 1, 0)]
    [InlineData(RaidPhase.Hold, 100, 0, 0, 0, 1)]
    [InlineData(RaidPhase.Hold, 0, 100, Math.PI, 0, 1)]
    public void Signaling_or_holding_it_keeps_pace_with_the_ship(RaidPhase phase, double speed, double shipSpeed, double heading, double thrust, double brake)
    {
        var input = Steer(phase, new Vec2(speed, 0), ShipAt(300, 0, velocityX: shipSpeed), heading);

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(brake, input.Brake);
    }

    /// <summary>
    /// Retreating east from a ship 200 px west, the hold point 100 px ahead: at 300 px/s it could not stop short of it
    /// any more, so it brakes and turns its nose round onto the ship; at 100 px/s it still flies on, nose ahead.
    /// </summary>
    [Theory]
    [InlineData(300, 0, 1, true)]
    [InlineData(100, 1, 0, false)]
    public void Coming_in_to_the_hold_point_it_turns_onto_the_ship_while_it_brakes(double speed, double thrust, double brake, bool turns)
    {
        var input = Steer(RaidPhase.Retreat, new Vec2(speed, 0), ShipAt(-200, 0));

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(brake, input.Brake);
        Assert.Equal(turns, input.Turn != 0);
    }

    /// <summary>With the ship 100 px from the wall's center and the raider between, its hold point is pulled inside the wall (1000 px, less 30 px of hull and clearance).</summary>
    [Fact]
    public void The_hold_point_stays_inside_the_wall()
    {
        var raider = TestEnemies.RaiderAt(new Vec2(900, 0), 0);
        var around = TestEnemies.Alone(raider, ShipAt(800, 0), TestArenas.OneAsteroid with { Asteroids = [] });

        var point = RaidPilot.HoldPoint(raider, TestEnemies.Raid, around);

        Assert.Equal(970, point.X, 9);
        Assert.Equal(0, point.Y, 9);
    }

    /// <summary>
    /// The ship at the origin and the raider 500 px west put the hold point at (-300, 0), on a gunship: it moves out of
    /// the gunship's hull circle (44.7 px, grown by the raider's 10 and its 20 px clearance), toward the raider.
    /// </summary>
    [Fact]
    public void The_hold_point_moves_off_another_enemy()
    {
        var raider = TestEnemies.RaiderAt(new Vec2(-500, 0), 0);
        var gunship = TestEnemies.GunshipAtOrigin() with { Motion = new ShipState(new Vec2(-300, 0), Vec2.Zero, 0) };
        var around = new Surroundings(ShipAt(0, 0), [raider, gunship], 0, TestArenas.Open, 0);

        var point = RaidPilot.HoldPoint(raider, TestEnemies.Raid, around);

        Assert.Equal(-300 - (Math.Sqrt(2000) + 30), point.X, 9);
        Assert.Equal(0, point.Y, 9);
    }
}
