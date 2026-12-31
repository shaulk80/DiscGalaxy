using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The test ship, whose nose is 10 px ahead of its center, near a planet of radius 100 at (300, 0) that hurts a ship by
/// 0.1 for each px/s above 100, straight into the surface. Half the speed bounces back.
/// </summary>
public class PlanetLandingTests
{
    private const double Step = 1.0 / 60;

    private static readonly Planet Planet = new(300, 0, 100, new GravityParameters(Surface: 60, Reach: 400, FallDrag: 0, BoostFade: 50), new ImpactParameters(FreeSpeed: 100, DamagePerSpeed: 0.1));

    private static readonly ArenaLayout Arena = TestArenas.Open with { Planet = Planet };

    /// <summary>For whole fights: the bounce of the game's arenas, so the ship does not fall back at more than the free speed.</summary>
    private static readonly ArenaLayout DullArena = Arena with { Bounce = 0.2 };

    private static readonly ShipParameters Parameters = TestShipParameters.NoDrag;

    /// <summary>A ship whose nose has just gone 1 px into the planet, flying with that velocity.</summary>
    private static Ship Touching(Vec2 velocity)
    {
        return Ship.Start(Parameters) with { Motion = new ShipState(new Vec2(191, 0), velocity, 0) };
    }

    [Theory]
    [InlineData(300, 0, 20)]
    [InlineData(150, 0, 5)]
    [InlineData(300, 250, 20)]
    [InlineData(100, 0, 0)]
    [InlineData(0, 400, 0)]
    [InlineData(-400, 0, 0)]
    public void An_impact_hurts_by_the_speed_straight_into_the_surface(double speedX, double speedY, double expectedDamage)
    {
        var landed = PlanetLanding.Resolve(Touching(new Vec2(speedX, speedY)), Parameters, Arena);

        Assert.Equal(Parameters.HullPoints - expectedDamage, landed.Ship.Hull, precision: 6);
        Assert.Equal(expectedDamage, landed.Hit?.Damage ?? 0, precision: 6);
        Assert.True(ArenaCollisions.IsClear(landed.Ship.Motion, Parameters.HullShape, Arena));
    }

    [Fact]
    public void An_impact_shows_where_the_hull_met_the_planet()
    {
        var hit = PlanetLanding.Resolve(Touching(new Vec2(300, 0)), Parameters, Arena).Hit;

        Assert.Equal(new Vec2(200, 0), hit!.Value.Position);
        Assert.Equal(DamageSource.PlanetImpact, hit.Value.Source);
    }

    /// <summary>The shield pays 2 energy per damage: a full bar takes the whole impact of 20, a bar of 10 only 5 of it.</summary>
    [Theory]
    [InlineData(100, 20, 0)]
    [InlineData(10, 5, 15)]
    public void A_raised_shield_takes_what_the_bar_can_pay(double energy, double expectedAbsorbed, double expectedHullLost)
    {
        var ship = Touching(new Vec2(300, 0)) with { Shield = new Shield(true), Energy = new EnergyBar(energy, 100) };

        var hit = PlanetLanding.Resolve(ship, Parameters, Arena).Hit!.Value;

        Assert.Equal(expectedAbsorbed, hit.Absorbed, precision: 6);
        Assert.Equal(expectedHullLost, hit.HullLost, precision: 6);
    }

    [Fact]
    public void An_asteroid_does_not_hurt()
    {
        var arena = TestArenas.Open with { Asteroids = [new Asteroid(300, 0, 100)] };

        var landed = PlanetLanding.Resolve(Touching(new Vec2(300, 0)), Parameters, arena);

        Assert.Null(landed.Hit);
        Assert.Equal(-150, landed.Ship.Motion.Velocity.X, precision: 6);
    }

    /// <summary>The ship bounces and gravity brings it back, all too slowly to be hurt a second time.</summary>
    [Fact]
    public void One_impact_counts_once_in_the_fight_and_its_report_names_the_planet()
    {
        var fight = FightWith(Ship.Start(Parameters) with { Motion = new ShipState(new Vec2(100, 0), new Vec2(200, 0), 0) });

        var hits = Flown(ref fight, 6);

        var hit = Assert.Single(hits);
        var entry = Assert.Single(fight.Damage.Entries);
        Assert.Equal(new DamageEntry(DamageSource.PlanetImpact, 0, hit.HullLost), entry);
        Assert.InRange(hit.Damage, 10, 15);
    }

    [Fact]
    public void A_ship_broken_by_the_planet_loses_the_fight_to_it()
    {
        var fight = FightWith(Ship.Start(Parameters) with { Hull = 1, Motion = new ShipState(new Vec2(150, 0), new Vec2(200, 0), 0) });

        Flown(ref fight, 2);

        Assert.Equal(FightOutcome.Lost, fight.Outcome);
        Assert.Equal(DamageSource.PlanetImpact, fight.Report()!.KillingBlow);
    }

    /// <summary>A round east from the ship stops at the planet and never reaches the drone behind it; it is not pulled off its line.</summary>
    [Fact]
    public void The_planet_stops_a_round_that_flies_straight()
    {
        var drone = Drone.Start(new DronePlacement(450, 0, 10, 20));
        var round = new Round(new Vec2(0, 60), new Vec2(1000, 0), 1, 5);

        var resolved = RoundFlight.Step([round], [drone], Arena, 0.5);

        Assert.Empty(resolved.Rounds);
        var hit = Assert.Single(resolved.Hits);
        Assert.Equal(HitTarget.Asteroid, hit.Target);
        Assert.Equal(220, hit.Position.X, precision: 6);
        Assert.Equal(60, hit.Position.Y, precision: 6);
    }

    private static Fight FightWith(Ship ship)
    {
        return Fight.Start(Parameters, [TestWeapons.Cannon], [Drone.Start(new DronePlacement(-5000, 0, 10, 20))]) with { Ship = ship };
    }

    private static List<ShipHit> Flown(ref Fight fight, double seconds)
    {
        var hits = new List<ShipHit>();
        for (var step = 0; step < seconds / Step; step++)
        {
            var next = fight.Step(ShipInput.None, WeaponInput.None, Parameters, DullArena, Step);
            fight = next.Fight;
            hits.AddRange(next.ShipHits);
        }

        return hits;
    }
}
