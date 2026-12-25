using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Mines of the <see cref="TestEnemies.Mines"/> (armed after 1 s, gone after 3 s, 20 px/s, set off within 30 px, 10 damage
/// within 40 px) against the test ship (a diamond reaching 10 px on each axis, 100 hull points, a shield ring at 15 px,
/// 2 energy per damage) at the origin, in steps of 0.1 s (decision 0056).
/// </summary>
public class HostileMineFieldTests
{
    /// <summary>A hatch 10 px ahead of the center and 4 px to its right, turned with the hull; without one, the center.</summary>
    [Theory]
    [InlineData(true, 0, 10, 4)]
    [InlineData(true, Math.PI / 2, -4, 10)]
    [InlineData(false, Math.PI / 2, 0, 0)]
    public void A_mine_is_laid_at_the_hatch_where_the_hull_glows(bool hatch, double heading, double x, double y)
    {
        var minelayer = TestEnemies.MinelayerAt(Vec2.Zero, heading, gun: new GunState(0, 0, 1, 0.05));
        var layer = TestEnemies.Mines with { Muzzle = hatch ? new HullPoint(10, 4) : null };
        var due = minelayer with { Kind = minelayer.Kind with { Layer = layer } };

        var mine = due.Aimed(new ShipState(new Vec2(400, 0), Vec2.Zero, 0), 0.1).Mine!.Value;

        Assert.Equal(x, mine.Position.X, 6);
        Assert.Equal(y, mine.Position.Y, 6);
        Assert.Equal(due.MuzzlePoint, mine.Position);
    }

    private const double Step = 0.1;

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static readonly Ship AtOrigin = Ship.Start(Parameters);

    private static HostileMinesResolved Stepped(Ship ship, params HostileMine[] mines)
    {
        return HostileMineField.Step(ship, mines, Parameters, TestArenas.Open, Step);
    }

    /// <summary>It lies still until it is armed, then moves 2 px a step toward the ship.</summary>
    [Theory]
    [InlineData(0.5, 200)]
    [InlineData(0.95, 198)]
    [InlineData(2, 198)]
    public void It_creeps_toward_the_ship_once_it_is_armed(double age, double expectedX)
    {
        var mine = Assert.Single(Stepped(AtOrigin, TestEnemies.MineAt(new Vec2(200, 0), age)).Mines);

        Assert.Equal(new Vec2(expectedX, 0), mine.Position);
        Assert.Equal(age + Step, mine.Age, 9);
    }

    /// <summary>The asteroid of radius 50 at (300, 0) lies between: the mine, 8 px across its half, slides along it and comes out on the ship's side.</summary>
    [Fact]
    public void It_creeps_round_an_asteroid()
    {
        var mine = HostileMine.Laid(new Vec2(370, 5), TestEnemies.Mines with { LifeSeconds = 100 }, default) with { Age = 2 };
        for (var step = 0; step < 200; step++)
        {
            mine = mine.Crept(Vec2.Zero, TestArenas.OneAsteroid, Step);
            Assert.True((mine.Position - new Vec2(300, 0)).Length >= 58 - 1e-6, $"It is inside the asteroid at {mine.Position}.");
        }

        Assert.True(mine.Position.X < 250, $"It is still at {mine.Position}.");
    }

    /// <summary>From the hull's corner at 10 px, the trigger reaches 40 px; a mine moves 2 px in the step. Unarmed, it lies beside the ship.</summary>
    [Theory]
    [InlineData(1.5, 41, true)]
    [InlineData(1.5, 43, false)]
    [InlineData(0.5, 20, false)]
    public void Only_an_armed_mine_blows_up_when_the_ships_hull_comes_near(double age, double x, bool blowsUp)
    {
        var resolved = Stepped(AtOrigin, TestEnemies.MineAt(new Vec2(x, 0), age));

        Assert.Equal(blowsUp ? 1 : 0, resolved.Blasts.Count);
        Assert.Equal(blowsUp ? 0 : 1, resolved.Mines.Count);
        Assert.Equal(blowsUp ? 90 : 100, resolved.Ship.Hull);
    }

    /// <summary>A layer whose mines need no time to arm: one laid within its trigger radius of the ship blows up in the same step.</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void A_mine_that_needs_no_time_to_arm_blows_up_as_it_is_laid(double armSeconds, int blasts)
    {
        var mine = HostileMine.Laid(new Vec2(30, 0), TestEnemies.Mines with { ArmSeconds = armSeconds }, default);

        Assert.Equal(blasts, Stepped(AtOrigin, mine).Blasts.Count);
    }

    [Fact]
    public void A_blast_takes_its_damage_from_the_ship_as_the_layers_mine()
    {
        var resolved = Stepped(AtOrigin, TestEnemies.MineAt(new Vec2(40, 0)));

        var hit = Assert.Single(resolved.ShipHits);
        Assert.Equal(new DamageSource(RosterShip.Enemy, TestEnemies.Minelayer, ShipAttack.Mine), hit.Source);
        Assert.Equal(new Vec2(10, 0), hit.Position);
        Assert.Equal(new Blast(new Vec2(38, 0), 40), Assert.Single(resolved.Blasts));
    }

    /// <summary>The raised shield's ring sets it off from 5 px farther than the hull, and takes the blast.</summary>
    [Fact]
    public void A_raised_shield_sets_it_off_at_its_ring_and_takes_the_blast()
    {
        var resolved = Stepped(AtOrigin with { Shield = new Shield(true) }, TestEnemies.MineAt(new Vec2(46, 0)));

        Assert.Equal(100, resolved.Ship.Hull);
        Assert.Equal(80, resolved.Ship.Energy.Amount);
        Assert.Equal(15, Assert.Single(resolved.ShipHits).Position.X, 6);
    }

    /// <summary>Its blast reaches 40 px, 50 from the ship's center: farther than the trigger, so one whose time runs out near the ship still hurts.</summary>
    [Theory]
    [InlineData(50, 90)]
    [InlineData(100, 100)]
    public void It_blows_up_where_it_lies_when_its_time_runs_out(double x, double hull)
    {
        var resolved = Stepped(AtOrigin, TestEnemies.MineAt(new Vec2(x, 0), age: 2.95));

        Assert.Single(resolved.Blasts);
        Assert.Empty(resolved.Mines);
        Assert.Equal(hull, resolved.Ship.Hull);
    }

    [Fact]
    public void Its_blast_spares_the_other_mines()
    {
        var resolved = Stepped(AtOrigin, TestEnemies.MineAt(new Vec2(40, 0)), TestEnemies.MineAt(new Vec2(50, 0)));

        Assert.Single(resolved.Blasts);
        Assert.Single(resolved.Mines);
    }

    /// <summary>The blast of a whole fight step hurts no target, not even its layer, and counts as damage taken from its mines.</summary>
    [Fact]
    public void In_a_fight_it_hurts_the_ship_alone()
    {
        var layer = TestEnemies.MinelayerAt(new Vec2(60, 0), gun: new GunState(0, 60));
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], [layer]) with { HostileMines = [TestEnemies.MineAt(new Vec2(35, 0))] };

        var step = fight.Step(ShipInput.None, WeaponInput.None, Parameters, TestArenas.Open, Step);

        Assert.Equal(TestEnemies.Minelayer.HullPoints, step.Fight.Targets[0].Hull);
        Assert.Equal(90, step.Fight.Ship.Hull);
        Assert.Equal(ShipAttack.Mine, Assert.Single(step.Fight.Damage.Entries).Source.Attack);
        Assert.Empty(step.Fight.HostileMines);
    }
}
