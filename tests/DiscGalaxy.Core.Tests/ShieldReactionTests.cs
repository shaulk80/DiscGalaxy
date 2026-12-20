using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// How enemies hold an attack back while the ship's shield is up (decision 0044). Every enemy here notices the shield
/// once it has been up for 0.4 s and holds one attack back for 1 s at most. One step lasts 0.1 s.
/// </summary>
public class ShieldReactionTests
{
    private const double Step = 0.1;

    private static readonly ShieldWaitParameters Wait = new(ShieldReaction: 0.4, MaxSeconds: 1);

    private static readonly EnemyKind Gunship = TestEnemies.Gunship with
    {
        Phases = [new EnemyPhase("stand-off", TestEnemies.Standoff with { ShieldWait = Wait })],
    };

    private static readonly EnemyKind Raider = TestEnemies.Raider with
    {
        Phases = [.. TestEnemies.Raider.Phases.Select(phase => phase.Hold is { } hold ? phase with { Hold = hold with { ShieldWait = Wait } } : phase)],
    };

    /// <summary>The ship at rest, 200 px ahead of an enemy at the origin: in the gunship's range and cone, and within the raider's ship range.</summary>
    private static readonly ShipState Ship = new(new Vec2(200, 0), Vec2.Zero, 0);

    private static Enemy GunshipWith(GunState gun = default, double heldBack = 0)
    {
        return TestEnemies.GunshipAtOrigin() with { Kind = Gunship, Gun = gun, Phase = new PhaseState(0, 1, HeldBackSeconds: heldBack) };
    }

    private static Enemy Moved(Enemy enemy, double shieldSeconds, params Missile[] missiles)
    {
        return (Enemy)enemy.Moved(new Surroundings(Ship, [enemy], 0, TestArenas.Open, 0) { ShieldSeconds = shieldSeconds, Missiles = missiles }, Step);
    }

    /// <summary>One step of flight and gun.</summary>
    private static Enemy Stepped(Enemy enemy, double shieldSeconds)
    {
        return (Enemy)Moved(enemy, shieldSeconds).Aimed(Ship, Step).Target;
    }

    /// <summary>Down, or up too short to be noticed, the shield does not matter; once noticed, the wind-up waits.</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(0.3, true)]
    [InlineData(0.4, false)]
    [InlineData(20, false)]
    public void A_gunship_holds_its_wind_up_back_while_the_shield_is_up(double shieldSeconds, bool windsUp)
    {
        Assert.Equal(windsUp, Stepped(GunshipWith(), shieldSeconds).Gun.Signaling);
    }

    /// <summary>The bait: the wind-up starts in the step the shield drops.</summary>
    [Fact]
    public void A_waiting_gunship_winds_up_at_once_when_the_shield_drops()
    {
        var waiting = Stepped(GunshipWith(), 1);

        Assert.False(waiting.Gun.Signaling);
        Assert.True(Stepped(waiting, 0).Gun.Signaling);
    }

    /// <summary>Against a shield that stays up it loses patience after ten steps of 0.1 s.</summary>
    [Fact]
    public void A_gunship_fires_at_a_shield_that_stays_up_when_its_patience_runs_out()
    {
        var gunship = GunshipWith();
        var steps = 0;
        while (!gunship.Gun.Signaling && steps < 100)
        {
            gunship = Stepped(gunship, 5);
            steps++;
        }

        Assert.InRange(steps, 11, 12);
    }

    /// <summary>A reaction never cancels a signal that has started, and the next attack gets a whole wait of its own.</summary>
    [Theory]
    [InlineData(0.2, 0)]
    [InlineData(0, 1)]
    public void An_attack_that_has_begun_goes_on_and_ends_the_wait(double windUp, int shotsLeft)
    {
        var gunship = Moved(GunshipWith(new GunState(windUp, 0, shotsLeft, 0.25), heldBack: 1), 5);

        Assert.False(gunship.Phase.HoldsBack);
        Assert.Equal(0, gunship.Phase.HeldBackSeconds);
        Assert.True(((Enemy)gunship.Aimed(Ship, Step).Target).Gun.Signaling);
    }

    /// <summary>Only time in which it would have attacked counts: not while its gun cools down, nor with the ship off its nose.</summary>
    [Theory]
    [InlineData(0, 0, 0.1)]
    [InlineData(1, 0, 0)]
    [InlineData(0, 1.5, 0)]
    public void A_gunships_patience_runs_only_while_an_attack_is_due(double cooldown, double heading, double waited)
    {
        var gunship = GunshipWith(new GunState(0, cooldown));

        var moved = Moved(gunship with { Motion = gunship.Motion with { Heading = heading } }, 5);

        Assert.Equal(waited, moved.Phase.HeldBackSeconds, 9);
    }

    [Fact]
    public void A_gunship_that_guards_against_a_missile_keeps_its_patience()
    {
        var both = Gunship with { Phases = [new EnemyPhase("stand-off", TestEnemies.Standoff with { MissileReaction = 0, ShieldWait = Wait })] };
        var missile = new Missile(new Vec2(0, 300), Math.PI, 0.5, 0, TestWeapons.Missile.Missile!);

        var moved = Moved(GunshipWith() with { Kind = both }, 5, missile);

        Assert.True(moved.Phase.Guarding);
        Assert.Equal(0, moved.Phase.HeldBackSeconds);
    }

    /// <summary>A hold (1 s) and a regroup (0.4 s) that are over go on while the shield is up, and end in a signal when it is down, not noticed yet, or was waited for long enough.</summary>
    [Theory]
    [InlineData("hold", 1, 5, 0, "hold")]
    [InlineData("hold", 1, 0, 0.5, "signal")]
    [InlineData("hold", 1, 0.3, 0, "signal")]
    [InlineData("hold", 1, 5, 1, "signal")]
    [InlineData("regroup", 0.4, 5, 0, "regroup")]
    [InlineData("regroup", 0.4, 0, 0.5, "signal")]
    public void A_raider_holds_its_signal_back_while_the_shield_is_up(string phase, double seconds, double shieldSeconds, double heldBack, string expected)
    {
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0, phase: TestEnemies.InRaidPhase(phase, seconds) with { HeldBackSeconds = heldBack }) with { Kind = Raider };

        Assert.Equal(expected, Moved(raider, shieldSeconds).CurrentPhase.Name);
    }

    /// <summary>The shield's time during the hold itself does not use up the patience; the next hold starts with a whole one.</summary>
    [Fact]
    public void A_raiders_patience_starts_when_its_hold_is_over()
    {
        var holding = TestEnemies.RaiderAt(Vec2.Zero, 0, phase: TestEnemies.InRaidPhase("hold", 0.5)) with { Kind = Raider };
        var impatient = TestEnemies.RaiderAt(Vec2.Zero, 0, phase: TestEnemies.InRaidPhase("hold", 1) with { HeldBackSeconds = 1 }) with { Kind = Raider };

        Assert.Equal(0, Moved(holding, 5).Phase.HeldBackSeconds);
        Assert.Equal(0, Moved(impatient, 5).Phase.HeldBackSeconds);
    }

    [Theory]
    [InlineData("signal", 0.2)]
    [InlineData("rush", 0.5)]
    public void A_raider_that_has_begun_its_attack_does_not_look_at_the_shield(string phase, double seconds)
    {
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0, new Vec2(100, 0), TestEnemies.InRaidPhase(phase, seconds)) with { Kind = Raider };

        Assert.Equal(phase, Moved(raider, 5).CurrentPhase.Name);
    }

    /// <summary>Without the values, as on Easy, a raised shield changes nothing.</summary>
    [Fact]
    public void Enemies_without_a_shield_wait_attack_a_raised_shield()
    {
        var gunship = GunshipWith() with { Kind = TestEnemies.Gunship };
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0, phase: TestEnemies.InRaidPhase("hold", 1));

        Assert.True(Stepped(gunship, 5).Gun.Signaling);
        Assert.NotNull(Moved(raider, 5).CurrentPhase.Signal);
    }

    /// <summary>In a whole fight the enemies see how long the shield has been up: raised for 2 s, then dropped, and the gunship winds up in that step.</summary>
    [Fact]
    public void In_a_fight_the_enemies_see_the_ships_shield()
    {
        var ship = TestShipParameters.Default;
        var patient = Gunship with { Phases = [new EnemyPhase("stand-off", TestEnemies.Standoff with { ShieldWait = new(0, 10) })] };
        var gunship = new Enemy(patient, new ShipState(new Vec2(-200, 0), Vec2.Zero, 0), patient.HullPoints);
        var fight = Fight.Start(ship, [TestWeapons.Missile], [gunship]);
        for (var step = 0; step < 20; step++)
        {
            fight = fight.Step(ShipInput.None with { Shield = true }, WeaponInput.None, ship, TestArenas.Open, Step).Fight;
            Assert.False(((Enemy)fight.Targets[0]).Gun.Signaling);
        }

        Assert.Equal(2, fight.Ship.Shield.UpSeconds, 9);
        var dropped = fight.Step(ShipInput.None, WeaponInput.None, ship, TestArenas.Open, Step).Fight;
        Assert.Equal(0, dropped.Ship.Shield.UpSeconds);
        Assert.True(((Enemy)dropped.Targets[0]).Gun.Signaling);
    }

    /// <summary>The game's own levels: no reaction on Easy, a slow one on Normal, a quicker one on Hard (owner, 2026-12-18).</summary>
    [Theory]
    [InlineData("brakk-gunship", "stand-off")]
    [InlineData("rustborn-raider", "hold")]
    [InlineData("rustborn-raider", "regroup")]
    public void The_games_enemies_notice_the_shield_quicker_at_a_harder_level(string id, string phaseName)
    {
        var catalog = GameDataFiles.Enemies();

        var reactions = Enum.GetValues<Difficulty>()
            .Select(difficulty => catalog.At(difficulty).Value!.Find(id)!.Phases.Single(phase => phase.Name == phaseName))
            .Select(phase => (phase.Standoff?.ShieldWait ?? phase.Hold?.ShieldWait)?.ShieldReaction)
            .ToList();

        Assert.Null(reactions[0]);
        Assert.True(reactions[1] > reactions[2], string.Join(", ", reactions));
    }
}
