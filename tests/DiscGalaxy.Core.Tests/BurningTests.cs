using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The test ship and enemies near a star of radius 100 at (300, 0) (decision 0072). Its heat reaches 200 px out from the surface and
/// burns 4 times a second, for 2 at the rim and 10 at the surface.
/// </summary>
public class BurningTests
{
    private const double Step = 1.0 / 60;

    private static readonly HeatParameters Heat = new(Reach: 200, Interval: 0.25, Rim: 2, Surface: 10);

    private static readonly Star Star = new(300, 0, 100, new GravityParameters(Surface: 60, Reach: 400, FallDrag: 0, BoostFade: 50), Heat);

    private static readonly ArenaLayout Arena = TestArenas.Open with { Star = Star };

    private static readonly ShipParameters Parameters = TestShipParameters.NoDrag;

    /// <summary>A step in which a pulse falls.</summary>
    private static Burned Pulse(Ship ship, params ITarget[] targets)
    {
        return Burning.Resolve(ship, Parameters, targets, Arena, 0.24, 0.26);
    }

    /// <summary>The ship at rest with its middle that far above the surface, on the star's left.</summary>
    private static Ship ShipAt(double height)
    {
        return Ship.Start(Parameters, new Vec2(200 - height, 0));
    }

    [Theory]
    [InlineData(250, 0)]
    [InlineData(200, 0)]
    [InlineData(100, 6)]
    [InlineData(50, 8)]
    [InlineData(0, 10)]
    [InlineData(-5, 10)]
    public void A_pulse_burns_harder_the_nearer_to_the_surface(double height, double expectedDamage)
    {
        var burned = Pulse(ShipAt(height));

        Assert.Equal(expectedDamage, burned.Hit?.Damage ?? 0, precision: 6);
        Assert.Equal(Parameters.HullPoints - expectedDamage, burned.Ship.Hull, precision: 6);
    }

    [Fact]
    public void The_heat_starts_at_its_rim_with_a_burn_that_counts()
    {
        Assert.Equal(2, Heat.DamageAt(199.999), precision: 3);
    }

    [Theory]
    [InlineData(0.24, 0.26, true)]
    [InlineData(0.26, 0.28, false)]
    [InlineData(0.49, 0.5, true)]
    [InlineData(0.5, 0.52, false)]
    public void A_pulse_falls_once_an_interval(double before, double after, bool expected)
    {
        Assert.Equal(expected, Heat.Pulses(before, after));
    }

    [Fact]
    public void The_heat_shows_on_the_side_of_the_hull_that_faces_the_star()
    {
        var hit = Pulse(ShipAt(100)).Hit!.Value;

        Assert.Equal(new Vec2(110, 0), hit.Position);
        Assert.Equal(DamageSource.StarHeat, hit.Source);
    }

    /// <summary>The shield pays 2 energy per damage: a full bar takes the whole pulse of 6, a bar of 4 only 2 of it.</summary>
    [Theory]
    [InlineData(100, 6, 0)]
    [InlineData(4, 2, 4)]
    public void A_raised_shield_takes_what_the_bar_can_pay(double energy, double expectedAbsorbed, double expectedHullLost)
    {
        var hit = Pulse(ShipAt(100) with { Shield = new Shield(true), Energy = new EnergyBar(energy, 100) }).Hit!.Value;

        Assert.Equal(expectedAbsorbed, hit.Absorbed, precision: 6);
        Assert.Equal(expectedHullLost, hit.HullLost, precision: 6);
    }

    /// <summary>The gunship's front shield takes the heat while it faces the star, as it takes a blast there.</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(Math.PI, false)]
    public void A_front_shield_takes_the_heat_it_faces(double heading, bool shielded)
    {
        var gunship = new Enemy(TestEnemies.Gunship, new ShipState(new Vec2(100, 0), Vec2.Zero, heading), TestEnemies.Gunship.HullPoints);

        var burned = Pulse(ShipAt(500), gunship);

        var burn = Assert.Single(burned.Burns);
        Assert.Equal(shielded, burn.Shielded);
        Assert.Equal(6, burn.Damage, precision: 6);
        Assert.Equal(shielded ? gunship.Hull : gunship.Hull - 6, burned.Targets[0].Hull, precision: 6);
    }

    [Fact]
    public void Only_unbroken_targets_in_the_heat_burn()
    {
        var hot = TestEnemies.At(new Vec2(100, 0), 0);
        var far = TestEnemies.At(new Vec2(-100, 0), 0);

        var burned = Pulse(ShipAt(500), far, hot, hot with { Hull = 0 });

        Assert.Equal(1, Assert.Single(burned.Burns).TargetIndex);
        Assert.Equal([far.Hull, hot.Hull - 6, 0], burned.Targets.Select(target => target.Hull));
    }

    [Fact]
    public void Without_a_star_or_between_the_pulses_nothing_burns()
    {
        var ship = ShipAt(100);
        var enemy = TestEnemies.At(new Vec2(100, 0), 0);

        Assert.Empty(Burning.Resolve(ship, Parameters, [enemy], TestArenas.Open, 0.24, 0.26).Burns);
        Assert.Null(Burning.Resolve(ship, Parameters, [enemy], Arena, 0.26, 0.28).Hit);
        Assert.Empty(Burning.Resolve(ship, Parameters, [enemy], Arena, 0.26, 0.28).Burns);
    }

    /// <summary>In a whole fight the ship at rest at the rim takes four pulses a second, and the result names the star.</summary>
    [Fact]
    public void A_fight_counts_the_heat_as_damage_of_the_star()
    {
        var still = Arena with { Star = Star with { Heat = Heat with { Surface = 2 } } };
        var fight = Fight.Start(Parameters, [], [], shipStart: new Vec2(100, 0));
        while (fight.Seconds < 1.1)
        {
            fight = fight.Step(ShipInput.None with { Brake = 1 }, WeaponInput.None, Parameters, still, Step).Fight;
        }

        var entry = Assert.Single(fight.Damage.Entries);
        Assert.Equal(DamageSource.StarHeat, entry.Source);
        Assert.Equal(8, entry.Hull, precision: 6);
    }

    /// <summary>The ship flies through the rim at x = 0 and back out: the heat cues once each way.</summary>
    [Theory]
    [InlineData(-1, 60, new[] { CueKind.HeatStart })]
    [InlineData(-1, -60, new CueKind[0])]
    [InlineData(3, -120, new[] { CueKind.HeatStart, CueKind.HeatStop })]
    [InlineData(1, 0, new[] { CueKind.HeatStart })]
    public void The_heat_cues_as_the_ship_gets_in_and_out(double x, double speed, CueKind[] expected)
    {
        var cold = Arena with { Star = Star with { Gravity = Star.Gravity with { Surface = 0.001 } } };
        var fight = Fight.Start(Parameters, [], [], shipStart: new Vec2(x, 0));
        fight = fight with { Ship = fight.Ship with { Motion = fight.Ship.Motion with { Velocity = new Vec2(speed, 0) } } };
        var cues = new List<CueKind>();
        for (var step = 0; step < 3; step++)
        {
            var next = fight.Step(ShipInput.None, WeaponInput.None, Parameters, cold, Step);
            cues.AddRange(next.Cues.Select(cue => cue.Kind));
            fight = next.Fight;
        }

        Assert.Equal(expected, cues);
    }

    [Fact]
    public void The_heat_stops_as_the_ship_breaks_up_in_it()
    {
        var fight = Fight.Start(Parameters, [], [], shipStart: new Vec2(100, 0)) with { Seconds = 0.24, InHeat = true };
        fight = fight with { Ship = fight.Ship with { Hull = 1 } };

        var step = fight.Step(ShipInput.None, WeaponInput.None, Parameters, Arena, Step);

        Assert.Equal(FightOutcome.Lost, step.Fight.Outcome);
        Assert.Equal([CueKind.HeatStop], step.Cues.Select(cue => cue.Kind));
    }

    /// <summary>An enemy whose last hull points the heat takes is broken and wins the fight; it sounds as a burn and a break-up.</summary>
    [Fact]
    public void An_enemy_broken_by_the_heat_counts_as_broken()
    {
        var enemy = TestEnemies.At(new Vec2(150, 0), Math.PI) with { Hull = 1 };
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], [enemy], shipStart: new Vec2(-5000, 0)) with { Seconds = 0.24 };

        var step = fight.Step(ShipInput.None, WeaponInput.None, Parameters, Arena, Step);

        Assert.True(Assert.Single(step.Burns).BrokeTarget);
        Assert.Equal(FightOutcome.Won, step.Fight.Outcome);
        Assert.Equal([FightSounds.Burn, FightSounds.Kill], FightSounds.Of(step, 20).Select(cue => cue.Sound));
    }

    /// <summary>
    /// Whatever its phase wants, an enemy in the heat flies out of it: straight out, or past a ship that is in its way there. One off the
    /// heat, on a course into it, brakes.
    /// </summary>
    [Theory]
    [InlineData(-5000)]
    [InlineData(20)]
    public void An_enemy_in_the_heat_leaves_it(double shipX)
    {
        var kind = TestEnemies.Raider with { Phases = [new EnemyPhase("signal", Signal: new SignalPart(100, 100))] };
        var fight = Fight.Start(Parameters with { HullPoints = 1e6 }, [], [new Enemy(kind, new ShipState(new Vec2(100, 0), Vec2.Zero, 0), 1000)], shipStart: new Vec2(shipX, 0));
        var isOut = false;
        while (fight.Seconds < 4 && !isOut)
        {
            fight = fight.Step(ShipInput.None with { Brake = 1 }, WeaponInput.None, Parameters, Arena, Step).Fight;
            isOut = Star.DamageAt(fight.Targets[0].Position) == 0;
        }

        Assert.True(isOut, $"It is still at {fight.Targets[0].Position}.");
    }
}
