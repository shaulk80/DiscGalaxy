using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Mortar"/> at the origin (decision 0046): how it keeps its distance, when it winds up and
/// where its shells are meant to land.
/// </summary>
public class BombardTests
{
    private const double Step = 0.1;

    /// <summary>A ship 300 px east of the mortar.</summary>
    private static ShipState ShipEast(Vec2 velocity = default, double heading = 0)
    {
        return new ShipState(new Vec2(300, 0), velocity, heading);
    }

    private static MortarShell? Lobbed(int shotsLeft, ShipState ship, EnemyKind? kind = null)
    {
        var due = TestEnemies.MortarAtOrigin(gun: new GunState(0, 0, shotsLeft, 0.05)) with { Kind = kind ?? TestEnemies.Mortar };
        return due.Aimed(ship, Step).Shell;
    }

    /// <summary>Range 500 px, with no least one; the nose may point away from the ship.</summary>
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(500, 0, true)]
    [InlineData(501, 0, false)]
    [InlineData(300, Math.PI, true)]
    public void It_winds_up_at_a_ship_within_its_range_wherever_its_nose_points(double distance, double heading, bool windsUp)
    {
        var ship = new ShipState(new Vec2(distance, 0), Vec2.Zero, 0);

        var aimed = (Enemy)TestEnemies.MortarAtOrigin(heading).Aimed(ship, Step).Target;

        Assert.Equal(windsUp, aimed.Gun.Signaling);
        Assert.Equal(windsUp ? 0.2 : 0, aimed.WindUpFraction, 9);
    }

    [Fact]
    public void A_wind_up_ends_in_a_salvo_of_one_shell_a_spot_then_a_cooldown()
    {
        var enemy = TestEnemies.MortarAtOrigin();
        var shells = 0;
        var opened = 0;
        for (var step = 0; step < 15; step++)
        {
            var shot = enemy.Aimed(ShipEast(), Step);
            enemy = (Enemy)shot.Target;
            shells += shot.Shell is null ? 0 : 1;
            opened += shot.OpensBurst ? 1 : 0;
            Assert.Null(shot.Round);
        }

        Assert.Equal(4, shells);
        Assert.Equal(1, opened);
        Assert.False(enemy.Gun.Signaling);
        Assert.True(enemy.Gun.Cooldown > 0);
    }

    /// <summary>
    /// The ship flies north (-Y), so its right is east: the first shell is meant for where it is, the others for where it
    /// may be in 1 s. At 200 px/s the turn of 30 degrees takes a spot 100 px beside the path and 173 px along it; at
    /// 80 px/s it would take it only 40 px beside, so the least distance of 60 px counts.
    /// </summary>
    [Theory]
    [InlineData(200, 4, 300, 0)]
    [InlineData(200, 3, 200, -173.2)]
    [InlineData(200, 2, 400, -173.2)]
    [InlineData(200, 1, 300, -200)]
    [InlineData(80, 3, 240, -69.3)]
    [InlineData(80, 2, 360, -69.3)]
    public void Each_shell_is_meant_for_its_spot_around_the_ships_path(double speed, int shotsLeft, double x, double y)
    {
        var shell = Assert.IsType<MortarShell>(Lobbed(shotsLeft, ShipEast(new Vec2(0, -speed))));

        Assert.Equal(x, shell.Spot.X, 1);
        Assert.Equal(y, shell.Spot.Y, 1);
        Assert.Equal(new DamageSource(RosterShip.Enemy, TestEnemies.Mortar, ShipAttack.Mortar), shell.Source);
    }

    /// <summary>A still ship has no path, so left and right are its nose's; here it points south (+Y), so its right is west.</summary>
    [Fact]
    public void The_spots_beside_a_still_ship_lie_beside_its_nose()
    {
        var shell = Assert.IsType<MortarShell>(Lobbed(2, ShipEast(heading: Math.PI / 2)));

        Assert.Equal(240, shell.Spot.X, 6);
        Assert.Equal(0, shell.Spot.Y, 6);
    }

    [Fact]
    public void An_enemy_that_leads_less_counts_in_less_of_the_ships_motion()
    {
        var shell = Assert.IsType<MortarShell>(Lobbed(1, ShipEast(new Vec2(0, -80)), TestEnemies.Mortar with { AimLead = 0.5 }));

        Assert.Equal(-40, shell.Spot.Y, 6);
    }

    /// <summary>The last spot at least 50 px ahead: for a still ship that lies before its nose (here north), and a ship at 80 px/s is led by its own 80 px.</summary>
    [Theory]
    [InlineData(0, -50)]
    [InlineData(80, -80)]
    public void A_spot_ahead_of_a_slow_ship_keeps_its_least_distance(double speed, double y)
    {
        var kind = TestEnemies.Mortar with { Mortar = TestEnemies.Salvo with { Spots = [new(1, Ahead: 50)] } };

        var shell = Assert.IsType<MortarShell>(Lobbed(1, ShipEast(new Vec2(0, -speed), -Math.PI / 2), kind));

        Assert.Equal(300, shell.Spot.X, 6);
        Assert.Equal(y, shell.Spot.Y, 6);
    }

    /// <summary>A blast does not hurt the mortar, so a ship right beside it is shelled like any other.</summary>
    [Fact]
    public void A_ship_beside_the_mortar_is_shelled_where_it_is()
    {
        var shell = Assert.IsType<MortarShell>(Lobbed(4, new ShipState(new Vec2(60, 0), Vec2.Zero, 0)));

        Assert.Equal(new Vec2(60, 0), shell.Spot);
    }

    [Fact]
    public void A_broken_mortar_lobs_nothing()
    {
        var broken = (Enemy)TestEnemies.MortarAtOrigin(gun: new GunState(0, 0, 4, 0.05)).Damaged(TestEnemies.Mortar.HullPoints);

        Assert.Null(broken.Aimed(ShipEast(), Step).Shell);
    }

    /// <summary>Its distance is 300 px: it flies at a ship farther away, and turns away from one that has come close, to back off.</summary>
    [Theory]
    [InlineData(600, 1, 0)]
    [InlineData(120, 0, 1)]
    public void It_closes_in_to_its_distance_and_backs_away_from_a_near_ship(double distance, double thrust, double turn)
    {
        var enemy = TestEnemies.MortarAtOrigin();
        var ship = new ShipState(new Vec2(distance, 0), Vec2.Zero, 0);

        var input = enemy.CurrentPhase.Part!.Steer(enemy, TestEnemies.Alone(enemy, ship, TestArenas.Open), Step);

        Assert.Equal(thrust, input.Thrust);
        Assert.Equal(turn, Math.Abs(input.Turn));
    }
}
