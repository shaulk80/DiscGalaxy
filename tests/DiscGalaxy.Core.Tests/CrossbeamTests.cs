using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The beam between two <see cref="TestEnemies.Cantor"/>s (decision 0057): when it is there, what it takes from the ship and what puts it out.</summary>
public class CrossbeamTests
{
    private const double Step = 0.1;

    /// <summary>The ship with a full bar at the position; its hull reaches 10 px ahead.</summary>
    private static Ship ShipAt(Vec2 position, bool shield = false)
    {
        return Ship.Start(TestShipParameters.Default) with { Motion = new ShipState(position, Vec2.Zero, 0), Shield = new Shield(shield) };
    }

    /// <summary>The pair 200 px above and below the origin, so many seconds into the beam's phase.</summary>
    private static ITarget[] Pair(double seconds = 1)
    {
        return [TestEnemies.CantorAt(new Vec2(0, -200), "beam", seconds, 1), TestEnemies.CantorAt(new Vec2(0, 200), "beam", seconds, 0)];
    }

    private static CrossbeamsResolved Burned(Ship ship, IReadOnlyList<ITarget> targets, double burnSeconds = 0, ArenaLayout? arena = null)
    {
        return CrossbeamFire.Step(ship, targets, burnSeconds, TestShipParameters.Default, arena ?? TestArenas.Open, Step);
    }

    /// <summary>A warning of 0.5 s, in which it does no harm, then 20 damage a second.</summary>
    [Theory]
    [InlineData(0.1, 0.2, 100)]
    [InlineData(0.4, 0.8, 100)]
    [InlineData(0.5, 1, 98)]
    [InlineData(1.4, 1, 98)]
    public void It_warns_and_then_burns(double seconds, double warning, double hull)
    {
        var resolved = Burned(ShipAt(Vec2.Zero), Pair(seconds));

        var beam = Assert.Single(resolved.Beams);
        Assert.Equal((0, 1), (beam.First, beam.Second));
        Assert.Equal(new Segment(new Vec2(0, -200), new Vec2(0, 200)), beam.Line);
        Assert.Equal(warning, beam.Warning, 6);
        Assert.Equal(hull, resolved.Ship.Hull, 6);
        Assert.Equal(hull < 100 ? ["beam"] : [], resolved.Loops);
    }

    /// <summary>The nose reaches 10 px ahead of the center, and the beam 2 px to each side of its line.</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(-11.9, true)]
    [InlineData(-12.1, false)]
    public void It_burns_a_ship_whose_hull_reaches_into_it(double x, bool burns)
    {
        var resolved = Burned(ShipAt(new Vec2(x, 30)), Pair());

        Assert.Equal(burns ? 98 : 100, resolved.Ship.Hull, 6);
        Assert.Equal(burns ? Step : 0, resolved.BurnSeconds);
        Assert.Equal(burns, resolved.ShipHits.Count == 1);
    }

    [Fact]
    public void Its_hit_names_the_beam_as_the_source()
    {
        var hit = Assert.Single(Burned(ShipAt(new Vec2(-5, 30)), Pair()).ShipHits);

        Assert.Equal(new DamageSource(RosterShip.Enemy, TestEnemies.Cantor, ShipAttack.Crossbeam), hit.Source);
        Assert.True((hit.Position - new Vec2(0, 30)).Length < 1e-6, $"It lies at {hit.Position}.");
    }

    /// <summary>The ring lies 15 px from the center; a point of damage costs 2 energy.</summary>
    [Theory]
    [InlineData(-16.9, 96)]
    [InlineData(-17.1, 100)]
    public void The_raised_shield_takes_it_at_its_ring(double x, double energy)
    {
        var resolved = Burned(ShipAt(new Vec2(x, 0), shield: true), Pair());

        Assert.Equal(energy, resolved.Ship.Energy.Amount, 6);
        Assert.Equal(100, resolved.Ship.Hull);
    }

    /// <summary>An asteroid of radius 50 at (300, 0): with the pair on both sides of it the beam is out, for a ship on either side of the rock.</summary>
    [Theory]
    [InlineData(300)]
    [InlineData(330)]
    public void An_asteroid_in_it_puts_it_out(double x)
    {
        ITarget[] pair = [TestEnemies.CantorAt(new Vec2(x, -200), "beam", 1, 1), TestEnemies.CantorAt(new Vec2(x, 200), "beam", 1, 0)];

        var resolved = Burned(ShipAt(new Vec2(x, 100)), pair, arena: TestArenas.OneAsteroid);

        var beam = Assert.Single(resolved.Beams);
        var edge = Math.Sqrt((50 * 50) - ((x - 300) * (x - 300)));
        Assert.False(beam.IsBurning);
        Assert.Equal(-edge, beam.Cover!.Value.From.Y, 6);
        Assert.Equal(edge, beam.Cover.Value.To.Y, 6);
        Assert.Equal(100, resolved.Ship.Hull);
        Assert.Empty(resolved.Loops);
    }

    [Fact]
    public void There_is_none_with_a_broken_partner()
    {
        var pair = Pair();
        pair[1] = pair[1].Damaged(1000);

        Assert.Empty(Burned(ShipAt(Vec2.Zero), pair).Beams);
    }

    /// <summary>A burn that goes on is felt anew every 0.4 s; the steps between take their damage quietly.</summary>
    [Fact]
    public void A_burn_that_goes_on_is_quiet_between_its_bites()
    {
        var seconds = 0.0;
        var loud = new List<int>();
        for (var step = 0; step < 10; step++)
        {
            var resolved = Burned(ShipAt(Vec2.Zero), Pair(), seconds);
            seconds = resolved.BurnSeconds;
            Assert.Equal(98, resolved.Ship.Hull, 6);
            if (!Assert.Single(resolved.ShipHits).Quiet)
            {
                loud.Add(step);
            }
        }

        Assert.Equal(3, loud.Count);
        Assert.Equal(0, loud[0]);
    }

    /// <summary>In a fight: its loop starts with the burn and stops with it, and its damage is counted. Steps as short as the game's, so the pair holds its places.</summary>
    [Fact]
    public void A_fight_counts_its_damage_and_loops_its_sound()
    {
        const double GameStep = 1.0 / 60;
        var fight = Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], Pair(0.05));
        var cues = new List<CueKind>();
        for (var step = 0; step < 120; step++)
        {
            var stepped = fight.Step(ShipInput.None, WeaponInput.None, TestShipParameters.Default, TestArenas.Open, GameStep);
            fight = stepped.Fight;
            cues.AddRange(stepped.Cues.Select(cue => cue.Kind));
        }

        Assert.Equal([CueKind.BeamStart, CueKind.BeamStop], cues);
        var entry = Assert.Single(fight.Damage.Entries);
        Assert.Equal(ShipAttack.Crossbeam, entry.Source.Attack);
        Assert.InRange(entry.Hull, 18, 22);
        Assert.Equal(entry.Hull, 100 - fight.Ship.Hull, 6);
    }
}
