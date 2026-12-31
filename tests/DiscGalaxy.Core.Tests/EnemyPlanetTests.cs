using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The test enemies near a planet of radius 100 at (300, 0) that pulls at 60 px/s² on its surface and hurts by 0.1 for each
/// px/s above 100, straight into the surface (decision 0071).
/// </summary>
public class EnemyPlanetTests
{
    private const double Step = 1.0 / 60;

    private static readonly Planet Planet = new(300, 0, 100, new GravityParameters(Surface: 60, Reach: 400, FallDrag: 0, BoostFade: 50), new ImpactParameters(FreeSpeed: 100, DamagePerSpeed: 0.1));

    private static readonly ArenaLayout Arena = TestArenas.Open with { Planet = Planet };

    /// <summary>So far away that no enemy fires at it.</summary>
    private static readonly ShipState FarShip = new(new Vec2(-5000, 0), Vec2.Zero, 0);

    private static TargetFlight Flown(Enemy enemy, ArenaLayout? arena = null)
    {
        ITarget target = enemy;
        return target.Flown(TestEnemies.Alone(enemy, FarShip, arena ?? Arena), Step);
    }

    /// <summary>A kind whose engines do nothing in the step, so only the pull moves it: it waits out its signal with the ship at rest.</summary>
    private static EnemyKind Idle(double share)
    {
        return TestEnemies.Raider with { Phases = [new EnemyPhase("signal", Signal: new SignalPart(100, 100))], GravityShare = share };
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0.5)]
    [InlineData(0)]
    public void An_enemy_is_pulled_by_its_share(double share)
    {
        var enemy = new Enemy(Idle(share), new ShipState(new Vec2(0, 0), Vec2.Zero, Math.PI), 20);

        var flown = Flown(enemy).Target;

        // 200 px above the surface, half the reach, the pull is half of that on the surface.
        Assert.Equal(30 * share * Step, flown.Velocity.X, precision: 6);
        Assert.Equal(0, flown.Velocity.Y, precision: 6);
    }

    /// <summary>The nose is 1 px in the planet; it flies in at this speed, faster than its brake could take away.</summary>
    [Theory]
    [InlineData(300, false)]
    [InlineData(180, false)]
    [InlineData(90, false)]
    [InlineData(300, true)]
    public void An_impact_hurts_an_enemy_unless_its_front_shield_met_the_planet(double speed, bool shielded)
    {
        var kind = shielded ? TestEnemies.Gunship : TestEnemies.Fighter with { HullPoints = 100 };
        var quick = kind with { Flight = kind.Flight with { MaxSpeed = 1000 }, GravityShare = 0 };
        var nose = quick.HullShape.Reach;
        var enemy = new Enemy(quick, new ShipState(new Vec2(200 - nose + 1, 0), new Vec2(speed, 0), 0), quick.HullPoints);

        var flown = Flown(enemy);

        var isHard = speed > 100;
        var lost = quick.HullPoints - flown.Target.Hull;
        Assert.Equal(isHard, flown.Impact is not null);
        Assert.Equal(shielded, flown.Impact?.Shielded ?? false);
        Assert.Equal(isHard && !shielded ? flown.Impact!.Value.Damage : 0, lost, precision: 6);
        Assert.InRange(flown.Impact?.Damage ?? 0, isHard ? (speed - 100) * 0.08 : 0, Math.Max(0, speed - 100) * 0.1);
        Assert.True(ArenaCollisions.IsClear(((Enemy)flown.Target).Motion, quick.HullShape, Arena));
    }

    [Fact]
    public void An_asteroid_does_not_hurt_an_enemy()
    {
        var rock = TestArenas.Open with { Asteroids = [new Asteroid(300, 0, 100)] };
        var enemy = TestEnemies.At(new Vec2(191, 0), 0, new Vec2(200, 0));

        var flown = Flown(enemy, rock);

        Assert.Null(flown.Impact);
        Assert.Equal(enemy.Hull, flown.Target.Hull);
    }

    /// <summary>An impact that takes an enemy's last hull points breaks it, wins the fight, and shows as one crash of that target.</summary>
    [Fact]
    public void An_enemy_broken_by_the_planet_counts_as_broken()
    {
        var fast = TestEnemies.Fighter with { Flight = TestEnemies.Fighter.Flight with { MaxSpeed = 1000 } };
        var enemy = new Enemy(fast, new ShipState(new Vec2(191, 0), new Vec2(300, 0), 0), 5);
        var ship = TestShipParameters.NoDrag;
        var fight = Fight.Start(ship, [TestWeapons.Cannon], [enemy]) with { Ship = Ship.Start(ship) with { Motion = FarShip } };

        var step = fight.Step(ShipInput.None, WeaponInput.None, ship, Arena, Step);

        var crash = Assert.Single(step.Crashes);
        Assert.Equal(0, crash.TargetIndex);
        Assert.True(crash.BrokeTarget);
        Assert.Equal(FightOutcome.Won, step.Fight.Outcome);
    }

    /// <summary>
    /// A raider that rushes at a ship on the far side only ever thrusts; just before it would crash it brakes instead. It
    /// does not while it is far off or on a course that misses the planet.
    /// </summary>
    [Theory]
    [InlineData(150, 0, true)]
    [InlineData(0, 0, false)]
    [InlineData(150, 200, false)]
    public void An_enemy_about_to_crash_brakes(double x, double y, bool brakes)
    {
        var weightless = TestEnemies.Raider with { GravityShare = 0 };
        var enemy = TestEnemies.RaiderAt(new Vec2(x, y), 0, new Vec2(200, 0), TestEnemies.InRaidPhase("rush")) with { Kind = weightless };
        ITarget target = enemy;

        var flown = target.Flown(TestEnemies.Alone(enemy, new ShipState(new Vec2(900, y), Vec2.Zero, 0), Arena), Step).Target;

        Assert.Equal(brakes, flown.Velocity.Length < 200);
    }
}
