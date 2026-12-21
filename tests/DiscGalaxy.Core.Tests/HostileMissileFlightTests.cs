using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Missiles of the <see cref="TestEnemies.Rockets"/> (100 px/s, 1 rad/s, 10 damage within 40 px) against the test ship (a
/// diamond reaching 10 px on each axis, 100 hull points, a shield ring at 15 px, 2 energy per damage) at the origin.
/// </summary>
public class HostileMissileFlightTests
{
    private const double Step = 0.1;

    private static readonly ShipParameters Parameters = TestShipParameters.Default with
    {
        Signature = new SignatureParameters(SignatureKind.Reflect, "Reflect", Energy: 20, Seconds: 0.5, Cooldown: 2, Reflect: new ReflectParameters(DamageFactor: 2, SpeedFactor: 1.5, RoundSeconds: 1, MissileTurnFactor: 3)),
    };

    private static readonly Ship AtOrigin = Ship.Start(Parameters);

    private static readonly Ship Reflecting = AtOrigin with { Signature = new Signature(0.3, 0, 1.7, false) };

    private static HostileMissilesResolved Fly(Ship ship, ArenaLayout arena, HostileMissile missile, params ITarget[] targets)
    {
        return HostileMissileFlight.Step(ship, Vec2.Zero, [missile], targets, Parameters, arena, Step);
    }

    /// <summary>The ship is west of the missile, which turns toward it by at most 0.1 rad a step, whichever way is shorter.</summary>
    [Theory]
    [InlineData(Math.PI / 2, (Math.PI / 2) + 0.1)]
    [InlineData(-Math.PI / 2, (-Math.PI / 2) - 0.1)]
    [InlineData(Math.PI - 0.05, Math.PI)]
    public void It_turns_toward_the_ship_and_flies_on(double heading, double expected)
    {
        var missile = Assert.Single(Fly(AtOrigin, TestArenas.Open, TestEnemies.MissileAt(new Vec2(300, 0), heading)).Missiles);

        Assert.Equal(0, Math.IEEERemainder(missile.Heading - expected, Math.Tau), 9);
        Assert.Equal(new Vec2(300, 0) + (Vec2.FromAngle(expected) * 10), missile.Position);
        Assert.Equal(2.9, missile.SecondsLeft, 9);
    }

    [Fact]
    public void It_bursts_on_the_hull_and_takes_its_damage()
    {
        var resolved = Fly(AtOrigin, TestArenas.Open, TestEnemies.MissileAt(new Vec2(15, 0), Math.PI));

        Assert.Equal(90, resolved.Ship.Hull);
        Assert.Equal(ShipAttack.Missile, Assert.Single(resolved.ShipHits).Source?.Attack);
        Assert.Equal(10, Assert.Single(resolved.Blasts).Center.X, 6);
        Assert.Empty(resolved.Missiles);
    }

    [Fact]
    public void A_raised_shield_takes_the_blast_at_its_ring()
    {
        var resolved = Fly(AtOrigin with { Shield = new Shield(true) }, TestArenas.Open, TestEnemies.MissileAt(new Vec2(20, 0), Math.PI));

        Assert.Equal(100, resolved.Ship.Hull);
        Assert.Equal(80, resolved.Ship.Energy.Amount);
        Assert.Equal(15, Assert.Single(resolved.ShipHits).Position.X, 6);
    }

    /// <summary>The ship slid 100 px north in the step, past a missile that lay on its way: the missile must not slip through.</summary>
    [Fact]
    public void A_fast_ship_does_not_slip_past_it()
    {
        var resolved = HostileMissileFlight.Step(AtOrigin, new Vec2(0, -100), [TestEnemies.MissileAt(new Vec2(0, 50), -Math.PI / 2)], [], Parameters, TestArenas.Open, Step);

        Assert.Single(resolved.ShipHits);
    }

    /// <summary>
    /// The asteroid reaches from x = 250 to 350, the wall lies at 1000: a missile that flies into one bursts there, before
    /// it could turn, and its blast (40 px) still reaches a ship close by.
    /// </summary>
    [Theory]
    [InlineData(355, Math.PI, 0, 100)]
    [InlineData(245, 0, 230, 90)]
    [InlineData(998, 0, 0, 100)]
    public void It_bursts_on_an_asteroid_and_on_the_wall(double x, double heading, double shipX, double hull)
    {
        var ship = AtOrigin with { Motion = new ShipState(new Vec2(shipX, 0), Vec2.Zero, 0) };

        var resolved = Fly(ship, TestArenas.OneAsteroid, TestEnemies.MissileAt(new Vec2(x, 0), heading));

        Assert.Single(resolved.Blasts);
        Assert.Empty(resolved.Missiles);
        Assert.Equal(hull, resolved.Ship.Hull);
    }

    [Theory]
    [InlineData(30, 90)]
    [InlineData(100, 100)]
    public void It_bursts_where_it_is_when_its_time_runs_out(double x, double hull)
    {
        var resolved = Fly(AtOrigin, TestArenas.Open, TestEnemies.MissileAt(new Vec2(x, 0), 0, secondsLeft: 0.05));

        Assert.Single(resolved.Blasts);
        Assert.Equal(hull, resolved.Ship.Hull);
    }

    /// <summary>Sent back at twice the damage and 1.5 times the speed, homing on the target that launched it, or straight back when that is broken.</summary>
    [Theory]
    [InlineData(false, 0, Math.PI / 2)]
    [InlineData(true, null, 0)]
    public void Reflect_sends_it_back_at_its_shooter(bool broken, int? target, double heading)
    {
        ITarget boat = TestEnemies.BoatAt(new Vec2(15, 200));
        var shooter = broken ? boat.Damaged(TestEnemies.Boat.HullPoints) : boat;

        var resolved = Fly(Reflecting, TestArenas.Open, TestEnemies.MissileAt(new Vec2(20, 0), Math.PI), shooter);

        Assert.Empty(resolved.ShipHits);
        Assert.Empty(resolved.Missiles);
        var back = Assert.Single(resolved.Reflected);
        Assert.Equal(target, back.Target);
        Assert.Equal(0, Math.IEEERemainder(back.Heading - heading, Math.Tau), 6);
        Assert.Equal(150, back.Velocity.Length, 6);
        Assert.Equal(20, back.Weapon.Damage);
        Assert.Equal(3, back.Weapon.TurnRate, 9);
        Assert.Equal(3, back.SecondsLeft, 9);
        Assert.Equal(new RoundReflected(back.Position, 0, 20), Assert.Single(resolved.Reflections));
    }
}
