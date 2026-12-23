using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The <see cref="TestEnemies.Minelayer"/> (decision 0056): how it circles the ship, when it winds up and where its mines lie.</summary>
public class LayPartTests
{
    private const double Step = 0.1;

    private static readonly ShipState StillShip = new(Vec2.Zero, Vec2.Zero, 0);

    private static Fight FightWith(Enemy layer, params HostileMine[] mines)
    {
        return Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], [layer]) with { HostileMines = mines };
    }

    private static FightStep Stepped(Fight fight)
    {
        return fight.Step(ShipInput.None, WeaponInput.None, TestShipParameters.Default, TestArenas.Open, Step);
    }

    /// <summary>Unlike the rocket boat, it does not coast while it signals and lays: the string must lie along its circle.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.2, 0)]
    [InlineData(0, 1)]
    public void It_goes_on_circling_while_it_winds_up_and_lays(double windUp, int shotsLeft)
    {
        var layer = TestEnemies.MinelayerAt(new Vec2(300, 0), Math.PI / 2, new Vec2(0, 200), new GunState(windUp, 0, shotsLeft, 0.1));

        var input = layer.CurrentPhase.Part!.Steer(layer, TestEnemies.Alone(layer, StillShip, TestArenas.Open), Step);

        Assert.Equal(1, input.Thrust);
        Assert.True(input.Turn > 0, "It does not turn round the ship.");
    }

    /// <summary>Range 500 px; the nose may point away from the ship.</summary>
    [Theory]
    [InlineData(500, 0, true)]
    [InlineData(500, Math.PI, true)]
    [InlineData(501, Math.PI, false)]
    public void It_winds_up_at_a_ship_within_its_range_wherever_its_nose_points(double distance, double heading, bool windsUp)
    {
        var aimed = (Enemy)TestEnemies.MinelayerAt(new Vec2(distance, 0), heading).Aimed(StillShip, Step).Target;

        Assert.Equal(windsUp, aimed.Gun.Signaling);
    }

    /// <summary>At most 4 mines out, 2 in a string: with 3 of its own out it waits; those of another layer do not count.</summary>
    [Theory]
    [InlineData(2, 0, true)]
    [InlineData(3, 0, false)]
    [InlineData(2, 5, true)]
    public void It_starts_no_string_that_would_pass_its_cap(int own, int others, bool windsUp)
    {
        var far = TestEnemies.MineAt(new Vec2(0, 400), age: 0);
        HostileMine[] mines = [.. Enumerable.Repeat(far, own), .. Enumerable.Repeat(far with { Shooter = 1 }, others)];

        var step = Stepped(FightWith(TestEnemies.MinelayerAt(new Vec2(300, 0)), mines));

        Assert.Equal(windsUp, ((Enemy)step.Fight.Targets[0]).Gun.Signaling);
    }

    /// <summary>A wind-up of 0.5 s, then two mines 0.25 s apart, each where the layer is as it lays it; both name it as their layer.</summary>
    [Fact]
    public void A_wind_up_ends_in_a_string_of_mines_along_its_path()
    {
        var fight = FightWith(TestEnemies.MinelayerAt(new Vec2(300, 0), Math.PI / 2, new Vec2(0, 200)));
        var laid = new List<FiredShot>();
        var bursts = 0;
        for (var step = 0; step < 9; step++)
        {
            var stepped = Stepped(fight);
            fight = stepped.Fight;
            laid.AddRange(stepped.Fired);
            bursts += stepped.Cues.Count(cue => cue.Kind == CueKind.Burst);
            Assert.All(stepped.Fired, shot => Assert.Equal(fight.Targets[0].Position, shot.Position));
        }

        Assert.Equal(2, laid.Count);
        Assert.All(laid, shot => Assert.Equal(WeaponKind.Mine, shot.Kind));
        Assert.Equal(1, bursts);
        Assert.Equal(laid.Select(shot => shot.Position), fight.HostileMines.Select(mine => mine.Position));
        Assert.All(fight.HostileMines, mine => Assert.Equal(0, mine.Shooter));
        Assert.True((laid[0].Position - laid[1].Position).Length > 40, "They lie on one spot.");
    }

    [Fact]
    public void A_broken_layer_lays_nothing()
    {
        var broken = (Enemy)TestEnemies.MinelayerAt(new Vec2(300, 0), gun: new GunState(0, 0, 2, 0.05)).Damaged(TestEnemies.Minelayer.HullPoints);

        Assert.Null(broken.Aimed(StillShip, Step).Mine);
    }
}
