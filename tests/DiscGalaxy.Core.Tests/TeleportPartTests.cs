using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The jump of the <see cref="TestEnemies.Marksman"/> (decision 0060): when it marks a spot, where, and how it lands.</summary>
public class TeleportPartTests
{
    private const double Step = 0.1;

    private const double Hull = 10;

    private static readonly ShipState StillShip = new(Vec2.Zero, Vec2.Zero, 0);

    /// <summary>The mark on the spot has shown for that long; it shows for 0.5 s.</summary>
    private static PhaseState Marking(Vec2 spot, double seconds)
    {
        return new PhaseState(0, seconds, Jump: new JumpState(spot, 0.5));
    }

    private static Enemy Moved(Enemy enemy, ShipState ship, ArenaLayout? arena = null, double seconds = 0, double step = Step)
    {
        return (Enemy)enemy.Moved(TestEnemies.Alone(enemy, ship, arena ?? TestArenas.Open) with { Seconds = seconds }, step);
    }

    /// <summary>It recharges for 1 s.</summary>
    [Theory]
    [InlineData(0.5, false)]
    [InlineData(0.85, false)]
    [InlineData(0.95, true)]
    public void It_marks_a_spot_once_it_has_recharged(double seconds, bool marks)
    {
        var moved = Moved(TestEnemies.MarksmanAt(new Vec2(300, 0), phase: new PhaseState(0, seconds)), StillShip);

        Assert.Equal(marks, moved.Mark is not null);
        Assert.Equal(marks ? 0 : null, moved.Mark?.Progress);
    }

    /// <summary>The mark shows for 0.5 s; then the enemy is on it at rest, its nose on the ship, and its next phase begins.</summary>
    [Fact]
    public void It_lands_on_the_mark_when_the_time_is_up()
    {
        var spot = new Vec2(0, 300);
        var waiting = Moved(TestEnemies.MarksmanAt(new Vec2(300, 0), Math.PI, Marking(spot, 0.2)), StillShip);
        var landed = Moved(TestEnemies.MarksmanAt(new Vec2(300, 0), Math.PI, Marking(spot, 0.45)), StillShip);

        Assert.Equal(0.6, waiting.Mark!.Value.Progress, 6);
        Assert.Equal(new Circle(spot, Hull), waiting.Mark.Value.Shape);
        Assert.Equal(new Vec2(300, 0), waiting.Position);
        Assert.Null(landed.Mark);
        Assert.Equal(spot, landed.Position);
        Assert.Equal(Vec2.Zero, landed.Velocity);
        Assert.Equal(-Math.PI / 2, landed.Motion.Heading, 6);
        Assert.Equal("snipe", landed.CurrentPhase.Name);
    }

    /// <summary>Whatever the time, the spot is 300 px from where the ship is at the landing if it flies straight on, clear of the asteroid and the wall, on another side of the ship, and with a clear line.</summary>
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0, 0, 200)]
    [InlineData(450, 0, 0)]
    [InlineData(-900, 0, 0)]
    [InlineData(-900, 0, -200)]
    public void The_spot_is_free_and_has_a_clear_line_to_the_ship(double shipX, double shipY, double shipSpeed)
    {
        var arena = TestArenas.OneAsteroid;
        var rock = arena.Asteroids[0].Shape;
        var ship = new ShipState(new Vec2(shipX, shipY), new Vec2(shipSpeed, 0), 0);
        var met = ship.Position + (ship.Velocity * 0.5);
        var from = new Vec2(0, 500);
        var spots = Enumerable.Range(0, 60).Select(second => Moved(TestEnemies.MarksmanAt(from, phase: new PhaseState(0, 1)), ship, arena, second).Mark!.Value.Shape.Center).ToList();

        Assert.All(spots, spot =>
        {
            Assert.Equal(300, (spot - met).Length, 6);
            Assert.True(spot.Length + Hull + 20 <= arena.Radius, $"{spot} is at the wall.");
            Assert.True((spot - rock.Center).Length >= rock.Radius + Hull + 20, $"{spot} is at the asteroid.");
            Assert.True(Math.Abs(Math.IEEERemainder((spot - met).Angle - (from - met).Angle, Math.Tau)) >= Math.PI / 3, $"{spot} is on the same side of the ship.");
            Assert.False(arena.Blocks(spot, met), $"The asteroid hides {spot}.");
        });
        Assert.True(spots.Distinct().Count() > 30, "The pilot could foresee the spot.");
    }

    /// <summary>Owner's hand test: jumps above and below the ship were out of view. With a vertical distance of its own every spot lies on the ellipse 300 px wide and 100 px high to each side.</summary>
    [Fact]
    public void Spots_above_and_below_the_ship_can_lie_nearer()
    {
        var teleport = TestEnemies.Teleport with { VerticalDistance = 100 };
        var kind = TestEnemies.Marksman with { Phases = [TestEnemies.Marksman.Phases[0] with { Teleport = teleport }, TestEnemies.Marksman.Phases[1]] };
        var enemy = TestEnemies.MarksmanAt(new Vec2(300, 0), phase: new PhaseState(0, 1)) with { Kind = kind };

        var spots = Enumerable.Range(0, 60).Select(second => Moved(enemy, StillShip, seconds: second).Mark!.Value.Shape.Center).ToList();

        Assert.All(spots, spot => Assert.Equal(1, new Vec2(spot.X / 300, spot.Y / 100).Length, 6));
        Assert.Contains(spots, spot => Math.Abs(spot.Y) > 90);
    }

    [Fact]
    public void The_same_fight_gives_the_same_spot()
    {
        var enemy = TestEnemies.MarksmanAt(new Vec2(300, 0), phase: new PhaseState(0, 1));
        var around = new Surroundings(StillShip, [enemy, enemy], 0, TestArenas.Open, 7);

        var first = ((Enemy)enemy.Moved(around, Step)).Phase.Jump.Spot;

        Assert.NotNull(first);
        Assert.Equal(first, ((Enemy)enemy.Moved(around, Step)).Phase.Jump.Spot);
    }

    /// <summary>Two that recharge in step mark in the same step: neighbors in the fight's list look for a spot from opposite sides of the ship, so whatever the time their spots lie far apart.</summary>
    [Fact]
    public void Two_enemies_that_mark_in_one_step_mark_spots_far_apart()
    {
        var enemy = TestEnemies.MarksmanAt(new Vec2(300, 0), phase: new PhaseState(0, 1));

        Assert.All(Enumerable.Range(0, 60), second =>
        {
            var around = new Surroundings(StillShip, [enemy, enemy], 0, TestArenas.Open, second);
            var first = ((Enemy)enemy.Moved(around, Step)).Phase.Jump.Spot!.Value;
            var other = ((Enemy)enemy.Moved(around with { Self = 1 }, Step)).Phase.Jump.Spot!.Value;
            Assert.True((first - other).Length > 200, $"At {second} s: {first} and {other}.");
        });
    }

    /// <summary>With the ship within 50 px of the spot at the landing it stays where it is and marks another one, for the whole time again.</summary>
    [Theory]
    [InlineData(40, false)]
    [InlineData(60, true)]
    public void It_does_not_land_on_the_ship(double shipToSpot, bool lands)
    {
        var spot = new Vec2(0, 300);
        var ship = new ShipState(spot + new Vec2(shipToSpot, 0), Vec2.Zero, 0);

        var moved = Moved(TestEnemies.MarksmanAt(new Vec2(300, 0), phase: Marking(spot, 0.45)), ship);

        Assert.Equal(lands, moved.Position == spot);
        Assert.Equal(lands ? null : 0, moved.Mark?.Progress);
        Assert.NotEqual(spot, moved.Phase.Jump.Spot);
    }

    /// <summary>In an arena with no room for a spot it stays, and goes on recharging.</summary>
    [Fact]
    public void Without_a_free_spot_it_stays()
    {
        var tight = TestArenas.Open with { Radius = 100 };

        var moved = Moved(TestEnemies.MarksmanAt(new Vec2(50, 0), phase: new PhaseState(0, 1)), StillShip, tight);

        Assert.Null(moved.Mark);
        Assert.Equal("teleport", moved.CurrentPhase.Name);
        Assert.True((moved.Position - new Vec2(50, 0)).Length < 10);
    }

    /// <summary>A teleport is no way out of a hit: neither the recharge nor the mark gets shorter by one.</summary>
    [Theory]
    [InlineData(0.5, false)]
    [InlineData(0.2, true)]
    public void A_hit_does_not_bring_the_jump_on(double seconds, bool marks)
    {
        var enemy = TestEnemies.MarksmanAt(new Vec2(300, 0), phase: marks ? Marking(new Vec2(0, 300), seconds) : new PhaseState(0, seconds));

        Assert.Equal(Moved(enemy, StillShip).Phase, Moved((Enemy)enemy.Damaged(5), StillShip).Phase);
    }

    [Fact]
    public void A_broken_enemy_shows_no_mark()
    {
        var broken = (Enemy)TestEnemies.MarksmanAt(new Vec2(300, 0), phase: Marking(new Vec2(0, 300), 0.2)).Damaged(1000);

        Assert.Null(broken.Mark);
        Assert.Empty(TeleportMark.Of([broken]));
    }

    /// <summary>Owner's hand test: a missile locked on it flies straight on once it has landed elsewhere; one that locks it after the landing follows it as ever.</summary>
    [Fact]
    public void A_missile_loses_its_lock_as_it_lands()
    {
        var weapon = TestWeapons.Missile.Missile!;
        var locked = new Missile(new Vec2(50, 0), 0, 5, 0, weapon);
        var enemy = TestEnemies.MarksmanAt(new Vec2(300, 0), phase: Marking(new Vec2(0, 300), 0.47));
        var fight = Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], [enemy]) with { Missiles = [locked] };

        var before = fight.Step(ShipInput.None, WeaponInput.None, TestShipParameters.Default, TestArenas.Open, 0.02).Fight;
        var landing = before.Step(ShipInput.None, WeaponInput.None, TestShipParameters.Default, TestArenas.Open, 0.02).Fight;
        var after = (landing with { Missiles = [.. landing.Missiles, locked] }).Step(ShipInput.None, WeaponInput.None, TestShipParameters.Default, TestArenas.Open, 0.02).Fight;

        Assert.Equal(0, before.Missiles[0].Target);
        Assert.Equal(new Vec2(0, 300), landing.Targets[0].Position);
        Assert.Null(landing.Missiles[0].Target);
        Assert.Equal(0, after.Missiles[0].Heading);
        Assert.Equal(0, after.Missiles[1].Target);
        Assert.True(after.Missiles[1].Heading > 0, "The new missile does not turn to the enemy.");
    }

    private static readonly EnemyKind Series = TestEnemies.Marksman with
    {
        Phases = [TestEnemies.Marksman.Phases[0] with { Teleport = TestEnemies.Teleport with { Series = 3, QuickRecharge = 0.2 } }, TestEnemies.Marksman.Phases[1]],
    };

    /// <summary>A series of three jumps: 0.2 s of recharge before the second and the third, 1 s before the first of the next.</summary>
    [Theory]
    [InlineData(0, 0.25, false, 0)]
    [InlineData(1, 0.05, false, 1)]
    [InlineData(1, 0.15, true, 1)]
    [InlineData(2, 0.15, true, 2)]
    [InlineData(3, 0.25, false, 3)]
    [InlineData(3, 0.95, true, 0)]
    public void Only_the_first_jump_of_a_series_waits_for_the_long_recharge(int done, double seconds, bool marks, int doneThen)
    {
        var enemy = TestEnemies.MarksmanAt(new Vec2(300, 0), phase: new PhaseState(0, seconds, Jump: new JumpState(Done: done))) with { Kind = Series };

        var moved = Moved(enemy, StillShip);

        Assert.Equal(marks, moved.Mark is not null);
        Assert.Equal(doneThen, moved.Phase.Jump.Done);
    }

    [Fact]
    public void A_landing_counts_as_a_jump_of_the_series_and_the_next_phase_keeps_the_count()
    {
        var phase = Marking(new Vec2(0, 300), 0.45);
        var enemy = TestEnemies.MarksmanAt(new Vec2(300, 0), phase: phase with { Jump = phase.Jump with { Done = 1 } }) with { Kind = Series };

        var landed = Moved(enemy, StillShip);

        Assert.Equal(new JumpState(Done: 2, Landed: true), landed.Phase.Jump);
        Assert.Equal(new JumpState(Done: 2), Moved(landed, StillShip).Phase.Jump);
    }

    private static readonly EnemyKind Evader = TestEnemies.Marksman with
    {
        Phases = [TestEnemies.Marksman.Phases[0] with { Teleport = TestEnemies.Teleport with { Evade = new TeleportEvadeParameters(MissileReaction: 0.5, MarkSeconds: 0.3, Cooldown: 6) } }, TestEnemies.Marksman.Phases[1]],
    };

    /// <summary>While it recharges it marks a spot for 0.3 s once a missile locked on it has flown 0.5 s, again after 6 s (it is 10 s into the fight), and not while it aims.</summary>
    [Theory]
    [InlineData(0.6, 0, null, 0, true)]
    [InlineData(0.4, 0, null, 0, false)]
    [InlineData(0.6, null, null, 0, false)]
    [InlineData(0.6, 0, 5.0, 0, false)]
    [InlineData(0.6, 0, 3.0, 0, true)]
    [InlineData(0.6, 0, null, 1, false)]
    public void It_jumps_early_to_get_away_from_a_missile(double flown, int? target, double? escapedAt, int phase, bool escapes)
    {
        var weapon = TestWeapons.Missile.Missile!;
        var missile = new Missile(Vec2.Zero, 0, weapon.FlightSeconds - flown, target, weapon);
        var enemy = TestEnemies.MarksmanAt(new Vec2(300, 0), phase: new PhaseState(phase, 0.2, Jump: new JumpState(EscapedAt: escapedAt))) with { Kind = Evader };

        var moved = (Enemy)enemy.Moved(TestEnemies.Alone(enemy, StillShip, TestArenas.Open) with { Seconds = 10, Missiles = [missile] }, Step);

        Assert.Equal(escapes, moved.Mark is not null);
        Assert.Equal(escapes ? 0.3 : 0, moved.Phase.Jump.MarkSeconds);
        Assert.Equal(escapes ? 10 : escapedAt, moved.Phase.Jump.EscapedAt);
    }

    /// <summary>An enemy without an evade of its own does not react to missiles.</summary>
    [Fact]
    public void Without_evade_a_missile_does_not_bring_the_jump_on()
    {
        var weapon = TestWeapons.Missile.Missile!;
        var enemy = TestEnemies.MarksmanAt(new Vec2(300, 0), phase: new PhaseState(0, 0.2));

        var moved = (Enemy)enemy.Moved(TestEnemies.Alone(enemy, StillShip, TestArenas.Open) with { Missiles = [new Missile(Vec2.Zero, 0, weapon.FlightSeconds - 1, 0, weapon)] }, Step);

        Assert.Null(moved.Mark);
    }

    /// <summary>The mark sounds from the spot; the jump cues where it left, silent, and where it lands.</summary>
    [Fact]
    public void A_teleport_cues_its_mark_and_its_jump()
    {
        var place = new Vec2(300, 0);
        var spot = new Vec2(0, 300);
        var other = TestEnemies.At(new Vec2(-500, 0), 0);
        var recharging = TestEnemies.MarksmanAt(place);
        var marking = TestEnemies.MarksmanAt(place, phase: Marking(spot, 0));
        var landed = TestEnemies.MarksmanAt(spot, phase: new PhaseState(1, 0, Jump: new JumpState(Done: 1, Landed: true)));

        Assert.Equal([new FightCue(CueKind.TeleportMark, spot, 1, "mark")], FightCues.Teleports([other, recharging], [other, marking]));
        Assert.Empty(FightCues.Teleports([other, marking], [other, marking]));
        Assert.Equal([new FightCue(CueKind.TeleportOut, place, 1), new FightCue(CueKind.TeleportIn, spot, 1, "jump")], FightCues.Teleports([other, marking], [other, landed]));
        Assert.Empty(FightCues.Teleports([other, marking], [other, marking.Damaged(1000)]));
    }
}
