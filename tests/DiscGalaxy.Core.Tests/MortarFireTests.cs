using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The test ship (a diamond reaching 10 px on each axis, 100 hull points, a shield ring at 15 px, 2 energy per damage) at
/// the origin and shells of the <see cref="TestEnemies.Salvo"/> (10 damage within 40 px, 1 s of flight).
/// </summary>
public class MortarFireTests
{
    private const double Step = 0.1;

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static readonly Ship AtOrigin = Ship.Start(Parameters);

    private static readonly DamageSource Source = new(RosterShip.Enemy, TestEnemies.Mortar, ShipAttack.Mortar);

    /// <summary>A shell for the spot, due to burst in the next step unless told otherwise.</summary>
    private static MortarShell ShellAt(double x, double y = 0, double age = 0.95)
    {
        return new MortarShell(new Vec2(300, 0), new Vec2(x, y), age, TestEnemies.Salvo, Source);
    }

    private static MortarFireResolved Burst(Ship ship, params MortarShell[] shells)
    {
        return MortarFire.Step(ship, shells, Parameters, Step);
    }

    [Fact]
    public void A_shell_harms_nothing_until_its_flight_is_over()
    {
        var resolved = Burst(AtOrigin, ShellAt(0, age: 0.5));

        Assert.Equal(0.6, Assert.Single(resolved.Shells).Progress, 9);
        Assert.Equal(AtOrigin, resolved.Ship);
        Assert.Empty(resolved.Blasts);
    }

    /// <summary>The hull reaches 10 px and the blast 40 px from its spot, so 49 px away still hits and 51 px does not; the shell bursts either way.</summary>
    [Theory]
    [InlineData(0, 90)]
    [InlineData(49, 90)]
    [InlineData(51, 100)]
    public void A_burst_hurts_a_ship_whose_hull_reaches_into_it(double x, double hull)
    {
        var resolved = Burst(AtOrigin, ShellAt(x));

        Assert.Equal(hull, resolved.Ship.Hull);
        Assert.Equal(hull < 100 ? 1 : 0, resolved.ShipHits.Count);
        Assert.Equal(new Blast(new Vec2(x, 0), 40), Assert.Single(resolved.Blasts));
        Assert.Empty(resolved.Shells);
    }

    /// <summary>The ring is 15 px out, so the raised shield is reached from up to 55 px; the hit shows on the ring toward the burst.</summary>
    [Theory]
    [InlineData(54, 80)]
    [InlineData(56, 100)]
    public void A_raised_shield_takes_the_burst_from_the_bar(double x, double energy)
    {
        var resolved = Burst(AtOrigin with { Shield = new Shield(true) }, ShellAt(x));

        Assert.Equal(100, resolved.Ship.Hull);
        Assert.Equal(energy, resolved.Ship.Energy.Amount);
        Assert.All(resolved.ShipHits, hit => Assert.Equal(new Vec2(15, 0), hit.Position));
    }

    [Fact]
    public void A_destroyed_ship_takes_no_more_bursts()
    {
        var resolved = Burst(AtOrigin with { Hull = 10 }, ShellAt(0), ShellAt(5));

        Assert.True(Assert.Single(resolved.ShipHits).Destroyed);
        Assert.Equal(2, resolved.Blasts.Count);
    }

    /// <summary>In a whole fight: an asteroid between the two stops nothing, the damage counts as the mortar's, and each burst is a blast.</summary>
    [Fact]
    public void In_a_fight_a_salvo_flies_over_an_asteroid_and_hits_a_still_ship()
    {
        var mortar = new Enemy(TestEnemies.Mortar, new ShipState(new Vec2(450, 0), Vec2.Zero, Math.PI), TestEnemies.Mortar.HullPoints);
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], [mortar]);
        var blasts = 0;
        for (var step = 0; step < 24; step++)
        {
            var result = fight.Step(ShipInput.None, WeaponInput.None, Parameters, TestArenas.OneAsteroid, Step);
            fight = result.Fight;
            blasts += result.Blasts.Count;
        }

        // The first and the last shell land on the still ship, the two beside it 60 px away, out of reach.
        Assert.Equal(4, blasts);
        Assert.Equal(new DamageEntry(Source, 0, 20), Assert.Single(fight.Damage.Entries));
    }

    [Fact]
    public void A_spot_beyond_the_wall_is_pulled_in_to_it()
    {
        var due = TestEnemies.MortarAtOrigin(gun: new GunState(0, 0, 1, 0.05));
        var ship = AtOrigin with { Motion = new ShipState(new Vec2(950, 0), new Vec2(200, 0), 0) };

        var resolved = HostileFire.Step(ship, Vec2.Zero, [due], [], Parameters, TestArenas.OneAsteroid, Step);

        Assert.Equal(1000, Assert.Single(resolved.Lobbed).Spot.X, 6);
        Assert.Equal(WeaponKind.Shell, Assert.Single(resolved.Fired).Kind);
    }

    /// <summary>A muzzle 10 px ahead of the center and 4 px to its right, turned with the hull; without one, the center.</summary>
    [Theory]
    [InlineData(true, 0, 10, 4)]
    [InlineData(true, Math.PI / 2, -4, 10)]
    [InlineData(false, Math.PI / 2, 0, 0)]
    public void A_shell_leaves_the_muzzle_as_the_hull_lies(bool muzzle, double heading, double x, double y)
    {
        var mortar = TestEnemies.MortarAtOrigin(heading, new GunState(0, 0, 1, 0.05));
        var salvo = TestEnemies.Salvo with { Muzzle = muzzle ? new HullPoint(10, 4) : null };
        var due = mortar with { Kind = mortar.Kind with { Mortar = salvo } };

        var shell = due.Aimed(new ShipState(new Vec2(400, 0), Vec2.Zero, 0), Step).Shell!.Value;

        Assert.Equal(x, shell.From.X, 6);
        Assert.Equal(y, shell.From.Y, 6);
    }
}
