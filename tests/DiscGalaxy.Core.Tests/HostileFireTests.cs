using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The test ship (a diamond reaching 10 px on each axis, 100 hull points, a shield at 2 energy per damage) at the
/// origin, hostile rounds of 10 damage flying at it, steps of 0.1 s.
/// </summary>
public class HostileFireTests
{
    private const double Step = 0.1;

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static readonly Ship AtOrigin = Ship.Start(Parameters);

    private static HostileFireResolved Fly(Ship ship, Vec2 shipMove, ArenaLayout arena, params Round[] rounds)
    {
        return HostileFire.Step(ship, shipMove, [], rounds, Parameters, arena, Step);
    }

    private static Round Westward(double x, double y)
    {
        return new Round(new Vec2(x, y), new Vec2(-500, 0), 1, 10);
    }

    [Fact]
    public void A_round_that_reaches_the_hull_strikes_the_ship_where_it_met_the_hull()
    {
        var resolved = Fly(AtOrigin, Vec2.Zero, TestArenas.Open, Westward(30, 0));

        var hit = Assert.Single(resolved.ShipHits);
        Assert.Equal(90, resolved.Ship.Hull);
        Assert.Equal(10, hit.Position.X, 6);
        Assert.Equal(0, hit.Position.Y, 6);
        Assert.Equal(new ShipHit(hit.Position, 10, 0, 10, false), hit);
        Assert.Empty(resolved.Rounds);
    }

    [Fact]
    public void A_raised_shield_stops_the_round_at_its_ring_and_takes_the_hit_from_the_bar()
    {
        // The ring is 15 px from the center; the round would reach the hull at 10 px.
        var shielded = AtOrigin with { Shield = new Shield(true) };

        var resolved = Fly(shielded, Vec2.Zero, TestArenas.Open, Westward(30, 0));

        var hit = Assert.Single(resolved.ShipHits);
        Assert.Equal(100, resolved.Ship.Hull);
        Assert.Equal(80, resolved.Ship.Energy.Amount);
        Assert.True(hit.IsShielded);
        Assert.Equal(15, hit.Position.X, 6);
        Assert.Empty(resolved.Rounds);
    }

    [Fact]
    public void A_round_that_stops_short_of_the_ring_flies_on()
    {
        var shielded = AtOrigin with { Shield = new Shield(true) };

        var resolved = Fly(shielded, Vec2.Zero, TestArenas.Open, Westward(66, 0));

        Assert.Empty(resolved.ShipHits);
        Assert.Equal(16, Assert.Single(resolved.Rounds).Position.X, 6);
    }

    [Fact]
    public void A_round_short_of_the_hull_flies_on_and_one_at_the_end_of_its_life_is_gone()
    {
        var resolved = Fly(AtOrigin, Vec2.Zero, TestArenas.Open, Westward(100, 0), Westward(100, 50) with { SecondsLeft = 0.05 });

        Assert.Equal(new Round(new Vec2(50, 0), new Vec2(-500, 0), 0.9, 10), Assert.Single(resolved.Rounds));
        Assert.Empty(resolved.ShipHits);
    }

    [Fact]
    public void An_asteroid_between_the_turret_and_the_ship_takes_the_round()
    {
        // The asteroid of radius 50 sits at (300, 0); the round would cross it before the ship.
        var resolved = Fly(AtOrigin, Vec2.Zero, TestArenas.OneAsteroid, Westward(400, 0) with { Velocity = new Vec2(-5000, 0) });

        Assert.Empty(resolved.ShipHits);
        var hit = Assert.Single(resolved.Hits);
        Assert.Equal(HitTarget.Asteroid, hit.Target);
        Assert.Equal(WeaponKind.Cannon, hit.Weapon);
        Assert.Equal(10, hit.Damage);
        Assert.Equal(100, resolved.Ship.Hull);
    }

    [Fact]
    public void A_ship_that_flew_across_a_round_in_one_step_is_still_hit()
    {
        // The ship moved from (0, -30) to the origin, past a round that hangs at (0, -15).
        var still = new Round(new Vec2(0, -15), Vec2.Zero, 1, 10);

        var resolved = Fly(AtOrigin, new Vec2(0, 30), TestArenas.Open, still);

        Assert.Equal(90, resolved.Ship.Hull);
    }

    [Fact]
    public void Hostile_rounds_pass_through_drones_and_a_destroyed_ship()
    {
        var drone = Drone.Start(new DronePlacement(50, 0, 10, 20));
        var wreck = AtOrigin with { Hull = 0 };

        var past = HostileFire.Step(AtOrigin, Vec2.Zero, [drone], [Westward(55, 0)], Parameters, TestArenas.Open, Step);
        var through = Fly(wreck, Vec2.Zero, TestArenas.Open, Westward(30, 0));

        Assert.Single(past.ShipHits);
        Assert.Equal(20, Assert.Single(past.Targets).Hull);
        Assert.Empty(through.ShipHits);
        Assert.Single(through.Rounds);
    }

    [Fact]
    public void A_turret_fires_at_the_ship_and_a_broken_one_does_not()
    {
        var turret = Drone.Start(new DronePlacement(200, 0, 10, 20, Gun: TestGuns.Gun with { WindUp = 0.05 }));
        var broken = turret.Damaged(20);

        var firing = HostileFire.Step(AtOrigin, Vec2.Zero, [turret], [], Parameters, TestArenas.Open, Step);
        var silent = HostileFire.Step(AtOrigin, Vec2.Zero, [broken], [], Parameters, TestArenas.Open, Step);

        Assert.Equal(new Vec2(150, 0), Assert.Single(firing.Rounds).Position);
        Assert.Equal(2, ((Drone)firing.Targets[0]).Gun.Cooldown);
        Assert.Empty(silent.Rounds);
        Assert.Empty(silent.Fired);
        Assert.Equal(default, ((Drone)silent.Targets[0]).Gun);
    }

    [Fact]
    public void A_turrets_round_is_reported_fired_from_its_center_toward_the_ship_with_its_index()
    {
        // The idle drone comes first, so the turret is target 1; it fires along -y, toward the ship at the origin.
        var idle = Drone.Start(new DronePlacement(-200, 0, 10, 20));
        var turret = Drone.Start(new DronePlacement(0, 200, 10, 20, Gun: TestGuns.Gun with { WindUp = 0.05 }));

        var firing = HostileFire.Step(AtOrigin, Vec2.Zero, [idle, turret], [], Parameters, TestArenas.Open, Step);

        Assert.Equal(new FiredShot(new Vec2(0, 200), new Vec2(0, -1), WeaponKind.Cannon, 1, 10), Assert.Single(firing.Fired));
        Assert.Equal(new FightCue(CueKind.Burst, new Vec2(0, 200), 1), Assert.Single(firing.Bursts));
    }

    [Theory]
    [InlineData("marksman-shot")]
    [InlineData(null)]
    public void A_round_is_reported_with_the_sound_its_gun_names(string? named)
    {
        var turret = Drone.Start(new DronePlacement(200, 0, 10, 20, Gun: TestGuns.Gun with { WindUp = 0.05, Sound = named }));

        var firing = HostileFire.Step(AtOrigin, Vec2.Zero, [turret], [], Parameters, TestArenas.Open, Step);

        Assert.Equal(named, Assert.Single(firing.Fired).Sound);
    }

    [Fact]
    public void A_burst_is_cued_at_its_first_round_only()
    {
        // A gun in mid-burst fires its next round, which opens nothing.
        var turret = Drone.Start(new DronePlacement(200, 0, 10, 20, Gun: TestGuns.Gun with { Shots = 3 }));
        var midBurst = turret with { Gun = new GunState(0, 0, 2, 0.05) };

        var firing = HostileFire.Step(AtOrigin, Vec2.Zero, [midBurst], [], Parameters, TestArenas.Open, Step);

        Assert.Single(firing.Fired);
        Assert.Empty(firing.Bursts);
    }
}
