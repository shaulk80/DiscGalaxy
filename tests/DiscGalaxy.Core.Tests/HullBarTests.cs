using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Which ships of a fight show a hull bar, how full it is and what it tells (decision 0064).</summary>
public class HullBarTests
{
    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static readonly Vec2 Spot = new(300, 0);

    private static Fight With(params ITarget[] targets)
    {
        return Fight.Start(Parameters, [TestWeapons.Cannon, TestWeapons.Cannon], targets);
    }

    private static IReadOnlyList<HullBar> Bars(Fight fight)
    {
        return HullBar.Of(fight, Parameters);
    }

    [Fact]
    public void Whole_ships_show_none()
    {
        Assert.Empty(Bars(With(TestEnemies.At(Spot, 0), TestEnemies.StalkerAt(Spot))));
    }

    /// <summary>The fighter has 20 hull points and reaches 10 px.</summary>
    [Theory]
    [InlineData(5, 0.75)]
    [InlineData(19, 0.05)]
    [InlineData(20, null)]
    public void A_damaged_target_shows_the_hull_it_has_left_until_it_breaks(double damage, double? left)
    {
        var bars = Bars(With(TestEnemies.At(Spot, 0).Damaged(damage)));

        Assert.Equal(left is { } fraction ? [new HullBar(Spot, 10, fraction, HullBarKind.Target)] : [], bars);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void A_cloak_hides_the_bar(bool cloaked, int count)
    {
        var enemy = TestEnemies.StalkerAt(Spot, cloak: new CloakState(cloaked ? 1 : 0));

        Assert.Equal(count, Bars(With(enemy with { Hull = enemy.Hull - 5 })).Count);
    }

    /// <summary>The raider repairs itself after 2 s without a hit, up to its full hull less the wear.</summary>
    [Theory]
    [InlineData(1.5, 5, HullBarKind.Target)]
    [InlineData(2, 5, HullBarKind.Repaired)]
    [InlineData(2, 10, HullBarKind.Target)]
    public void A_target_that_repairs_itself_is_told_apart(double calm, double wear, HullBarKind expected)
    {
        var raider = TestEnemies.RaiderAt(Spot, 0);
        var hurt = raider with { Hull = raider.FullHull - 10, Repair = new RepairState(calm, wear) };

        Assert.Equal(expected, Assert.Single(Bars(With(hurt))).Kind);
    }

    /// <summary>The patient, hit a moment ago, does not repair itself; the hurt mender only mends.</summary>
    [Fact]
    public void A_target_a_mender_repairs_is_told_apart_and_its_mender_is_not()
    {
        var patient = TestEnemies.MenderAt(Spot, "run-in", damage: 20, calm: 0);
        var mender = TestEnemies.MenderAt(Spot + new Vec2(60, 0), damage: 8, patient: 0);

        var bars = Bars(With(patient, mender with { Repair = mender.Repair with { Wear = 8 } }));

        Assert.Equal([HullBarKind.Repaired, HullBarKind.Target], bars.Select(bar => bar.Kind));
    }

    /// <summary>The test ship has 100 hull points and reaches as far as its hull; below 30% its bar warns.</summary>
    [Theory]
    [InlineData(100, null)]
    [InlineData(60, false)]
    [InlineData(30, false)]
    [InlineData(29, true)]
    [InlineData(0, null)]
    public void The_players_ship_shows_its_own_bar_which_warns_when_low(double hull, bool? low)
    {
        var fight = With(TestEnemies.At(Spot, 0));

        var bars = Bars(fight with { Ship = fight.Ship with { Hull = hull } });

        var expected = new HullBar(Vec2.Zero, Parameters.HullShape.Reach, hull / 100, HullBarKind.Player);
        Assert.Equal(low is null ? [] : [expected], bars);
        Assert.All(bars, bar => Assert.Equal(low, bar.IsLow));
    }

    /// <summary>Low is a warning for the player alone: an enemy near its end keeps its color.</summary>
    [Fact]
    public void A_target_is_never_low()
    {
        Assert.False(Assert.Single(Bars(With(TestEnemies.At(Spot, 0).Damaged(19)))).IsLow);
    }

    /// <summary>A bar 1.5 times as long as its ship is wide, 90 px at most.</summary>
    [Theory]
    [InlineData(20, 60)]
    [InlineData(30, 90)]
    [InlineData(112, 90)]
    public void A_bar_is_as_long_as_its_ship_is_wide_up_to_a_limit(double radius, double length)
    {
        var look = new HullBarLook([1, 0, 0], [0, 1, 0], [1, 0, 0], Strength: 0.7, LostStrength: 0.2, Backing: 0.4, Width: 1.5, MaxLength: 90, Height: 3, Gap: 10);

        Assert.Equal(length, look.Length(radius), 9);
    }

    [Theory]
    [InlineData(HullBarChoice.All, new[] { HullBarKind.Target, HullBarKind.Repaired, HullBarKind.Player })]
    [InlineData(HullBarChoice.Enemies, new[] { HullBarKind.Target, HullBarKind.Repaired })]
    [InlineData(HullBarChoice.Player, new[] { HullBarKind.Player })]
    [InlineData(HullBarChoice.None, new HullBarKind[0])]
    public void Only_the_bars_the_player_wants_show(HullBarChoice choice, HullBarKind[] expected)
    {
        var raider = TestEnemies.RaiderAt(Spot, 0);
        var repaired = raider with { Hull = raider.FullHull - 10, Repair = new RepairState(2, 5) };
        var fight = With(TestEnemies.At(Spot * 2, 0).Damaged(5), repaired);

        var bars = HullBar.Of(fight with { Ship = fight.Ship with { Hull = 50 } }, Parameters, choice);

        Assert.Equal(expected, bars.Select(bar => bar.Kind));
    }

    [Fact]
    public void A_ship_that_left_through_the_portal_shows_none()
    {
        var fight = With(TestEnemies.At(Spot, 0));
        var left = fight with { Ship = fight.Ship with { Hull = 50 }, Portal = new Portal(new Circle(Vec2.Zero, 50), 0, 30, 2, 2) };

        Assert.Equal(FightOutcome.Fled, left.Outcome);
        Assert.Empty(Bars(left));
    }
}
