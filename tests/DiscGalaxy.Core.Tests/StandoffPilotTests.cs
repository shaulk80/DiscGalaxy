using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Gunship"/> at the origin, nose east, flying its standoff (closes in to 300 px, fires
/// within 0.1 rad, gun range 500) against a still ship, in steps of 0.1 s.
/// </summary>
public class StandoffPilotTests
{
    private static ShipInput Steer(Enemy gunship, double shipX, double shipY)
    {
        var ship = new ShipState(new Vec2(shipX, shipY), Vec2.Zero, 0);
        return TestEnemies.Standoff.Steer(gunship, TestEnemies.Alone(gunship, ship, TestArenas.Open), 0.1);
    }

    /// <summary>Far ahead it closes in; within the keep distance it brakes; with the ship off to a side it brakes and turns there at its full rate.</summary>
    [Theory]
    [InlineData(800, 0, 1, 0)]
    [InlineData(200, 0, 0, 0)]
    [InlineData(-100, 800, 0, 1)]
    [InlineData(-100, -800, 0, -1)]
    public void It_closes_in_to_the_keep_distance_and_turns_toward_the_ship(double shipX, double shipY, double thrust, double turn)
    {
        var input = Steer(TestEnemies.GunshipAtOrigin(), shipX, shipY);

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(1 - thrust, input.Brake);
        Assert.Equal(turn, input.Turn);
    }

    /// <summary>The ship 450 px ahead: at rest it closes in; at 200 px/s it needs 200 px to stop, which would take it past 300 px, so it brakes.</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(200, 0)]
    public void It_brakes_in_time_to_stop_at_the_keep_distance(double speed, double thrust)
    {
        var input = Steer(TestEnemies.GunshipAtOrigin(new Vec2(speed, 0)), 450, 0);

        Assert.Equal(thrust, input.Thrust);
    }

    /// <summary>
    /// Owner's hand test: hiding behind an asteroid within the keep distance left the gunship still. With the ship
    /// 280 px ahead and the asteroid of <see cref="TestArenas.OneAsteroid"/> (at 300, 0, radius 50) between them, it
    /// flies on; with the line clear it brakes.
    /// </summary>
    [Theory]
    [InlineData(100, 1)]
    [InlineData(-100, 0)]
    public void It_flies_on_while_an_asteroid_blocks_its_line_to_the_ship(double gunshipX, double thrust)
    {
        var gunship = TestEnemies.GunshipAtOrigin() with { Motion = new ShipState(new Vec2(gunshipX, 0), Vec2.Zero, 0) };
        var shipX = gunshipX + 280;
        var ship = new ShipState(new Vec2(shipX, 0), Vec2.Zero, 0);
        var arena = gunshipX > 0 ? TestArenas.OneAsteroid : TestArenas.OneAsteroid with { Asteroids = [] };

        var input = TestEnemies.Standoff.Steer(gunship, TestEnemies.Alone(gunship, ship, arena), 0.1);

        Assert.Equal(thrust, input.Thrust);
    }

    /// <summary>From (100, 0), with the ship hiding at (380, 0) behind the asteroid at (300, 0), it comes around the rock within 15 s until its line to the ship is clear.</summary>
    [Fact]
    public void It_comes_around_an_asteroid_the_ship_hides_behind()
    {
        ITarget gunship = TestEnemies.GunshipAtOrigin() with { Motion = new ShipState(new Vec2(100, 0), Vec2.Zero, 0) };
        var ship = new ShipState(new Vec2(380, 0), Vec2.Zero, Math.PI);
        var asteroid = TestArenas.OneAsteroid.Asteroids[0].Shape;
        var clear = false;
        for (var step = 0; step < 900 && !clear; step++)
        {
            gunship = gunship.Moved(new Surroundings(ship, [gunship], 0, TestArenas.OneAsteroid, step / 60.0), 1.0 / 60);
            clear = new Segment(gunship.Position, ship.Position).EntersAt(asteroid) is null;
        }

        Assert.True(clear, $"The gunship is still behind the asteroid at {gunship.Position}.");
    }

    /// <summary>
    /// Owner's hand test (screenshots): holding still next to an asteroid, it kept its nose turned off the rock, away
    /// from the ship, and never fired. At (300, -96), 46 px off the asteroid of <see cref="TestArenas.OneAsteroid"/>,
    /// with the ship 214 px away at (500, -20) in plain view and its nose on it, it keeps its nose there.
    /// </summary>
    [Fact]
    public void Holding_next_to_an_asteroid_it_keeps_its_nose_on_the_ship()
    {
        var position = new Vec2(300, -96);
        var ship = new ShipState(new Vec2(500, -20), Vec2.Zero, 0);
        var gunship = TestEnemies.GunshipAtOrigin() with { Motion = new ShipState(position, Vec2.Zero, (ship.Position - position).Angle) };

        var input = TestEnemies.Standoff.Steer(gunship, TestEnemies.Alone(gunship, ship, TestArenas.OneAsteroid), 0.1);

        Assert.Equal(0, input.Thrust);
        Assert.Equal(0, input.Turn, 9);
    }

    /// <summary>
    /// Owner's hand test of M7 task 8b: aiming at the lead point showed a circling ship the open flank. Holding with the
    /// ship 200 px ahead, crossing south at 200 px/s (its lead point about 0.4 rad off the nose): while the gun cools
    /// down the nose, and its shield, stays on the ship; when the gun is ready or winds up it turns onto the lead point.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(0, 0, 1)]
    [InlineData(0.2, 0, 1)]
    public void Holding_it_faces_the_ship_while_its_gun_cools_down_and_the_lead_point_to_fire(double windUp, double cooldown, double turn)
    {
        var gunship = TestEnemies.GunshipAtOrigin() with { Gun = new GunState(windUp, cooldown) };
        var ship = new ShipState(new Vec2(200, 0), new Vec2(0, 200), 0);

        var input = TestEnemies.Standoff.Steer(gunship, TestEnemies.Alone(gunship, ship, TestArenas.Open), 0.1);

        Assert.Equal(0, input.Thrust);
        Assert.Equal(turn, input.Turn, 9);
    }

    /// <summary>
    /// Holding with the ship 200 px ahead (decision 0054): a mate nearer than the spacing, to its right (south), makes it
    /// strafe left with the brake off, one to its left the other way; beyond the spacing, or without one, it only brakes.
    /// While it still comes in at 100 px/s it brakes as well.
    /// </summary>
    [Theory]
    [InlineData(100, 50, 0, -1, 0)]
    [InlineData(100, -50, 0, 1, 0)]
    [InlineData(100, 150, 0, 0, 1)]
    [InlineData(0, 50, 0, 0, 1)]
    [InlineData(100, 50, 100, -1, 1)]
    public void Holding_it_slides_aside_from_a_mate_nearer_than_the_spacing(double spacing, double mateY, double speed, int side, double brake)
    {
        var gunship = TestEnemies.GunshipAtOrigin(new Vec2(speed, 0));
        var mate = gunship with { Motion = new ShipState(new Vec2(0, mateY), Vec2.Zero, 0) };
        var around = new Surroundings(new ShipState(new Vec2(200, 0), Vec2.Zero, 0), [gunship, mate], 0, TestArenas.Open, 0);

        var input = (TestEnemies.Standoff with { Spacing = spacing }).Steer(gunship, around, 0.1);

        Assert.Equal(side, Math.Sign(input.Strafe));
        Assert.Equal(brake, input.Brake);
        Assert.Equal(0, input.Thrust);
    }

    /// <summary>The gun may wind up with the ship in range (500) and within 0.1 rad of the nose, at any distance in range.</summary>
    [Theory]
    [InlineData(400, 0, true)]
    [InlineData(100, 5, true)]
    [InlineData(400, 100, false)]
    [InlineData(600, 0, false)]
    public void It_may_fire_when_the_ship_is_in_range_and_in_its_cone(double shipX, double shipY, bool expected)
    {
        var ship = new ShipState(new Vec2(shipX, shipY), Vec2.Zero, 0);

        Assert.Equal(expected, TestEnemies.Standoff.MayFire(TestEnemies.GunshipAtOrigin(), ship));
    }

    /// <summary>
    /// Closing in on a ship 800 px east, it flies straight through a raider 60 px ahead, a little south or north of
    /// its way, as it does alone (decision 0025).
    /// </summary>
    [Theory]
    [InlineData(5.0)]
    [InlineData(-5.0)]
    [InlineData(null)]
    public void It_flies_through_another_enemy_on_its_way(double? raiderY)
    {
        var gunship = TestEnemies.GunshipAtOrigin();
        var ship = new ShipState(new Vec2(800, 0), Vec2.Zero, 0);
        IReadOnlyList<ITarget> targets = raiderY is { } y ? [gunship, TestEnemies.RaiderAt(new Vec2(60, y), 0)] : [gunship];

        var input = TestEnemies.Standoff.Steer(gunship, new Surroundings(ship, targets, 0, TestArenas.Open, 0), 0.1);

        Assert.Equal(0, input.Turn);
        Assert.Equal(1, input.Thrust);
    }
}
