using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The <see cref="TestEnemies.Stalker"/> (decision 0059): where it cloaks, from where it strikes, and what it does when its cloak runs out or is broken.</summary>
public class AmbushPartTests
{
    private const double Step = 0.1;

    private static readonly ShipState StillShip = new(Vec2.Zero, Vec2.Zero, 0);

    /// <summary>Cloaked for 1.5 s of its 2 s, so its shortest stalk of 1 s is over.</summary>
    private static readonly CloakState Stalked = new(0.5);

    /// <summary>The enemy after one step beside the still ship: its flight, then its gun.</summary>
    private static Enemy Stepped(Enemy enemy, ArenaLayout? arena = null)
    {
        var moved = enemy.Moved(TestEnemies.Alone(enemy, StillShip, arena ?? TestArenas.Open), 0.001);
        return (Enemy)moved.Aimed(StillShip, Step).Target;
    }

    private static double ToShip(Vec2 from)
    {
        return (from * -1).Angle;
    }

    /// <summary>Within 150 px of the ship, from any side of it.</summary>
    [Theory]
    [InlineData(-140, 0, true)]
    [InlineData(140, 0, true)]
    [InlineData(0, 140, true)]
    [InlineData(-100, -100, true)]
    [InlineData(-160, 0, false)]
    [InlineData(0, 160, false)]
    public void Cloaked_it_strikes_from_any_side_near_the_ship(double x, double y, bool strikes)
    {
        var place = new Vec2(x, y);

        var stepped = Stepped(TestEnemies.StalkerAt(place, ToShip(place), Stalked));

        Assert.Equal(strikes, stepped.Gun.Signaling);
        Assert.Equal(!strikes, stepped.IsCloaked);
    }

    [Theory]
    [InlineData(1.1, false)]
    [InlineData(0.9, true)]
    public void It_stalks_for_a_moment_before_it_strikes(double cloakLeft, bool strikes)
    {
        var stepped = Stepped(TestEnemies.StalkerAt(new Vec2(-140, 0), 0, new CloakState(cloakLeft)));

        Assert.Equal(strikes, stepped.Gun.Signaling);
    }

    /// <summary>When its cloak is gone before it struck, it attacks from anywhere in its gun's range of 500 px, but only once.</summary>
    [Theory]
    [InlineData(450, false, true)]
    [InlineData(520, false, false)]
    [InlineData(450, true, false)]
    public void Uncloaked_it_attacks_once_from_where_it_is(double distance, bool fired, bool attacks)
    {
        var enemy = TestEnemies.StalkerAt(new Vec2(distance, 0), Math.PI, new CloakState(0, 2)) with { Phase = new PhaseState(0, 1, Fired: fired) };

        Assert.Equal(attacks, Stepped(enemy).Gun.Signaling);
    }

    /// <summary>Owner's hand test: shooting in all directions stopped all its attacks. A hit that breaks the cloak now brings the attack on at once.</summary>
    [Fact]
    public void A_hit_that_breaks_its_cloak_does_not_stop_its_attack()
    {
        var hit = (Enemy)TestEnemies.StalkerAt(new Vec2(300, 0), Math.PI, new CloakState(1)).Damaged(1);

        Assert.False(hit.IsCloaked);
        Assert.True(Stepped(hit).Gun.Signaling);
    }

    /// <summary>The asteroid of radius 50 at (300, 0) lies between the ship and an enemy at 400 px, but not one at 200 px.</summary>
    [Theory]
    [InlineData(400, false)]
    [InlineData(200, true)]
    public void It_does_not_fire_at_an_asteroid_in_the_way(double distance, bool attacks)
    {
        var enemy = TestEnemies.StalkerAt(new Vec2(distance, 0), Math.PI, new CloakState(0, 2));

        Assert.Equal(attacks, Stepped(enemy, TestArenas.OneAsteroid).Gun.Signaling);
    }

    [Theory]
    [InlineData(390, true)]
    [InlineData(410, false)]
    public void It_cloaks_only_near_the_ship(double distance, bool cloaks)
    {
        Assert.Equal(cloaks, Stepped(TestEnemies.StalkerAt(new Vec2(distance, 0))).IsCloaked);
    }

    /// <summary>The wind-up takes 0.5 s and the last 0.2 s of it stand still, as does the burst.</summary>
    [Theory]
    [InlineData(0.2, 0, true)]
    [InlineData(0.35, 0, false)]
    [InlineData(0, 1, false)]
    public void It_turns_after_the_ship_only_in_the_first_part_of_its_wind_up(double windUp, int shotsLeft, bool turns)
    {
        var enemy = TestEnemies.StalkerAt(new Vec2(-140, 0), 0.5, new CloakState(0, 2), new GunState(windUp, 0, shotsLeft, 0.1));

        var input = enemy.CurrentPhase.Part!.Steer(enemy, TestEnemies.Alone(enemy, StillShip, TestArenas.Open), Step);

        Assert.Equal(turns, input.Turn != 0);
    }

    /// <summary>It circles the still ship in its cloak, strikes from near it, and cloaks again only after it recovered; each time it cloaks, one burst.</summary>
    [Fact]
    public void It_circles_the_ship_strikes_and_starts_over()
    {
        var ship = TestShipParameters.Default with { HullPoints = 10_000 };
        var enemy = TestEnemies.StalkerAt(new Vec2(200, 0), Math.PI) with { Kind = TestEnemies.Stalker with { Cloak = TestEnemies.Cloak with { Seconds = 4 } } };
        var fight = Fight.Start(ship, [TestWeapons.Cannon], [enemy]);
        var cues = new List<FightCue>();
        while (fight.Seconds < 30)
        {
            var step = fight.Step(ShipInput.None, WeaponInput.None, ship, TestArenas.Open, 1.0 / 60);
            fight = step.Fight;
            cues.AddRange(step.Cues);
        }

        var strikes = cues.Where(cue => cue.Kind == CueKind.WindUp).ToList();
        Assert.True(strikes.Count >= 3, $"Only {strikes.Count} strikes.");
        Assert.All(strikes, strike => Assert.InRange(strike.Position.Length, 0, 160));
        Assert.InRange(cues.Count(cue => cue.Kind == CueKind.CloakOn) - strikes.Count, 0, 1);
    }
}
