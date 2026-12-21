using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The <see cref="TestEnemies.Boat"/> (decision 0047): how it circles the ship, when it winds up and where its missiles leave.</summary>
public class SkirmishTests
{
    private const double Step = 0.1;

    private static readonly ShipState StillShip = new(Vec2.Zero, Vec2.Zero, 0);

    private static ShipInput Steer(Enemy boat)
    {
        return boat.CurrentPhase.Part!.Steer(boat, TestEnemies.Alone(boat, StillShip, TestArenas.Open), Step);
    }

    /// <summary>300 px east of the ship, flying south or north: it goes on round the ship the way it flies.</summary>
    [Theory]
    [InlineData(100)]
    [InlineData(-100)]
    public void It_circles_on_the_way_it_flies(double velocityY)
    {
        var boat = TestEnemies.BoatAt(new Vec2(300, 0), Math.PI / 2 * Math.Sign(velocityY), new Vec2(0, velocityY));

        ITarget flown = boat;
        for (var step = 0; step < 10; step++)
        {
            flown = flown.Moved(TestEnemies.Alone((Enemy)flown, StillShip, TestArenas.Open), Step);
        }

        Assert.Equal(Math.Sign(velocityY), Math.Sign(flown.Position.Angle));
        Assert.InRange(Math.Abs(flown.Position.Angle), 0.3, 1.5);
    }

    /// <summary>A minute around a still ship: it stays about its 300 px away.</summary>
    [Fact]
    public void It_keeps_its_distance_from_a_still_ship()
    {
        const double Frame = 1.0 / 60;
        ITarget boat = TestEnemies.BoatAt(new Vec2(300, 0));
        var distances = new List<double>();
        for (var step = 0; step < 3600; step++)
        {
            boat = boat.Moved(TestEnemies.Alone((Enemy)boat, StillShip, TestArenas.Open), Frame);
            distances.Add(boat.Position.Length);
        }

        Assert.InRange(distances.Min(), 200, 300);
        Assert.InRange(distances.Max(), 300, 400);
    }

    [Fact]
    public void It_flies_away_from_a_ship_that_comes_near()
    {
        var boat = TestEnemies.BoatAt(new Vec2(60, 0), 0, new Vec2(100, 0));

        ITarget flown = boat;
        for (var step = 0; step < 10; step++)
        {
            flown = flown.Moved(TestEnemies.Alone((Enemy)flown, StillShip, TestArenas.Open), Step);
        }

        Assert.True(flown.Position.Length > 200, $"It is {flown.Position.Length:0} px away.");
    }

    /// <summary>The moment to hit it: from the wind-up to the last missile it flies straight on.</summary>
    [Theory]
    [InlineData(0.2, 0, true)]
    [InlineData(0, 1, true)]
    [InlineData(0, 0, false)]
    public void It_coasts_while_it_signals_and_fires(double windUp, int shotsLeft, bool coasts)
    {
        var input = Steer(TestEnemies.BoatAt(new Vec2(300, 0), gun: new GunState(windUp, 0, shotsLeft, 0.1)));

        Assert.Equal(coasts, input == ShipInput.None);
    }

    /// <summary>Range 500 px; the nose may point away from the ship.</summary>
    [Theory]
    [InlineData(500, 0, true)]
    [InlineData(500, Math.PI, true)]
    [InlineData(501, Math.PI, false)]
    public void It_winds_up_at_a_ship_within_its_range_wherever_its_nose_points(double distance, double heading, bool windsUp)
    {
        var aimed = (Enemy)TestEnemies.BoatAt(new Vec2(distance, 0), heading).Aimed(StillShip, Step).Target;

        Assert.Equal(windsUp, aimed.Gun.Signaling);
    }

    /// <summary>The ship is west of the boat, whose nose points north: the first missile leaves half a radian to one side of west, the second to the other.</summary>
    [Fact]
    public void A_wind_up_ends_in_a_salvo_that_leaves_to_both_sides_of_the_ship()
    {
        var boat = TestEnemies.BoatAt(new Vec2(300, 0), -Math.PI / 2);
        var missiles = new List<HostileMissile>();
        var opened = 0;
        for (var step = 0; step < 15; step++)
        {
            var shot = boat.Aimed(StillShip, Step);
            boat = (Enemy)shot.Target;
            missiles.AddRange(shot.Missile is { } missile ? [missile] : []);
            opened += shot.OpensBurst ? 1 : 0;
        }

        Assert.Equal([-0.5, 0.5], missiles.Select(missile => Math.Round(Math.IEEERemainder(missile.Heading - Math.PI, Math.Tau), 6)));
        Assert.All(missiles, missile => Assert.Equal(new Vec2(300, 0), missile.Position));
        Assert.All(missiles, missile => Assert.Equal(new DamageSource(RosterShip.Enemy, TestEnemies.Boat, ShipAttack.Missile), missile.Attacker));
        Assert.Equal(1, opened);
        Assert.True(boat.Gun.Cooldown > 0);
    }

    /// <summary>The boat asked is the second of two, both in range and ready but for the mate's gun and hull; the mate's cooldown is 2 s, its turn 0.4 s of it.</summary>
    [Theory]
    [InlineData(0.2, 0, 0, true)]
    [InlineData(0, 1, 0, true)]
    [InlineData(0, 0, 1.7, true)]
    [InlineData(0, 0, 1.5, false)]
    [InlineData(0, 0, 0, true)]
    public void It_waits_while_a_mate_has_the_turn(double windUp, int shotsLeft, double cooldown, bool waits)
    {
        var mate = TestEnemies.BoatAt(new Vec2(-300, 0), gun: new GunState(windUp, cooldown, shotsLeft, 0.1));

        Assert.Equal(waits, Waits([mate, TestEnemies.BoatAt(new Vec2(300, 0))], 1));
    }

    /// <summary>No turn is left to a broken mate, to one out of range, to another kind, or by the first of two that are ready together.</summary>
    [Fact]
    public void It_waits_for_no_one_who_cannot_take_the_turn()
    {
        var boat = TestEnemies.BoatAt(new Vec2(300, 0));
        var signaling = new GunState(0.2, 0);
        var broken = TestEnemies.BoatAt(new Vec2(-300, 0), gun: signaling).Damaged(TestEnemies.Boat.HullPoints);
        var far = TestEnemies.BoatAt(new Vec2(-900, 0));
        var other = TestEnemies.At(new Vec2(-300, 0), 0) with { Gun = signaling };

        Assert.All<ITarget>([broken, far, other], mate => Assert.False(Waits([mate, boat], 1)));
        Assert.False(Waits([boat, TestEnemies.BoatAt(new Vec2(-300, 0))], 0));
    }

    /// <summary>Whether the target leaves the turn to another in the next step, so its launcher stays quiet.</summary>
    private static bool Waits(IReadOnlyList<ITarget> targets, int self)
    {
        var moved = (Enemy)targets[self].Moved(new Surroundings(StillShip, targets, self, TestArenas.Open, 0), Step);
        var aimed = (Enemy)moved.Aimed(StillShip, Step).Target;
        Assert.Equal(moved.Phase.HoldsBack, !aimed.Gun.Signaling);
        return moved.Phase.HoldsBack;
    }

    [Fact]
    public void A_broken_boat_launches_nothing()
    {
        var broken = (Enemy)TestEnemies.BoatAt(new Vec2(300, 0), gun: new GunState(0, 0, 2, 0.05)).Damaged(TestEnemies.Boat.HullPoints);

        Assert.Null(broken.Aimed(StillShip, Step).Missile);
    }
}
