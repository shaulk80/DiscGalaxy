using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The pickups of a fight: an energy pickup 100 px east of the origin and a repair pickup 100 px west, both of radius
/// 20; energy gives 30 and is back after 10 s, repair gives 25 and is back after 20 s. The ship is the 20 px
/// <see cref="TestHulls.Diamond"/> with a bar of 100 and 100 hull points.
/// </summary>
public class PickupFieldTests
{
    private const double Step = 1.0 / 60;

    private static readonly PickupRules Rules = new(
        Radius: 20,
        Energy: new PickupValues(Amount: 30, Respawn: 10),
        Repair: new PickupValues(Amount: 25, Respawn: 20),
        Spots: [new PickupSpot(PickupKind.Energy, 100, 0), new PickupSpot(PickupKind.Repair, -100, 0)]);

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    /// <summary>The ship at rest at that x, with that much energy and hull.</summary>
    private static Ship ShipAt(double x, double energy, double hull)
    {
        var start = Ship.Start(Parameters);
        return start with { Motion = new ShipState(new Vec2(x, 0), Vec2.Zero, 0), Energy = start.Energy with { Amount = energy }, Hull = hull };
    }

    [Fact]
    public void Every_spot_starts_with_its_pickup_ready_and_none_without_data()
    {
        var pickups = PickupField.Start(Rules);

        Assert.Equal(
            [new Pickup(PickupKind.Energy, new Circle(new Vec2(100, 0), 20), 0, 10), new Pickup(PickupKind.Repair, new Circle(new Vec2(-100, 0), 20), 0, 20)],
            pickups);
        Assert.All(pickups, pickup => Assert.True(pickup.IsReady));
        Assert.Empty(PickupField.Start(null));
    }

    [Theory]
    // The diamond reaches 10 px ahead of its center, the pickup 20 px around its own: they meet at 30 px.
    [InlineData(70, 40, 100, PickupKind.Energy, 30)]
    [InlineData(100, 40, 100, PickupKind.Energy, 30)]
    [InlineData(100, 85, 100, PickupKind.Energy, 15)]
    [InlineData(-70, 100, 40, PickupKind.Repair, 25)]
    [InlineData(-100, 100, 90, PickupKind.Repair, 10)]
    public void Touching_a_ready_pickup_takes_it_and_gives_what_there_is_room_for(double x, double energy, double hull, PickupKind kind, double gained)
    {
        var collected = PickupField.Collect(ShipAt(x, energy, hull), Parameters, PickupField.Start(Rules), Rules, Step);

        var taken = Assert.Single(collected.Taken);
        Assert.Equal(kind, taken.Kind);
        Assert.Equal(gained, taken.Gained, 9);
        Assert.Equal(kind == PickupKind.Energy ? energy + gained : energy, collected.Ship.Energy.Amount, 9);
        Assert.Equal(kind == PickupKind.Repair ? hull + gained : hull, collected.Ship.Hull, 9);
        Assert.False(collected.Pickups[taken.Index].IsReady);
        Assert.Equal(Rules.ValuesOf(kind).Respawn, collected.Pickups[taken.Index].Wait);
    }

    [Theory]
    [InlineData(69, 40, 40)]
    [InlineData(0, 40, 40)]
    [InlineData(100, 100, 40)]
    [InlineData(-100, 40, 100)]
    public void A_pickup_out_of_reach_or_with_nothing_to_give_stays(double x, double energy, double hull)
    {
        var ship = ShipAt(x, energy, hull);

        var collected = PickupField.Collect(ship, Parameters, PickupField.Start(Rules), Rules, Step);

        Assert.Empty(collected.Taken);
        Assert.Equal(ship, collected.Ship);
        Assert.All(collected.Pickups, pickup => Assert.True(pickup.IsReady));
    }

    [Fact]
    public void A_taken_pickup_comes_back_after_its_respawn_time_and_can_be_taken_again()
    {
        var pickups = PickupField.Collect(ShipAt(100, 10, 100), Parameters, PickupField.Start(Rules), Rules, Step).Pickups;
        var takenAgain = 0;
        var seconds = 0.0;

        // The ship stays on the spot with room in its bar; the pickup is away 10 s, then taken again at once.
        while (takenAgain == 0 && seconds < 15)
        {
            var collected = PickupField.Collect(ShipAt(100, 10, 100), Parameters, pickups, Rules, Step);
            pickups = collected.Pickups;
            takenAgain = collected.Taken.Count;
            seconds += Step;
        }

        Assert.Equal(1, takenAgain);
        Assert.Equal(10, seconds, 0.05);
    }

    [Fact]
    public void Halfway_back_a_pickup_shows_half_its_return()
    {
        var away = new Pickup(PickupKind.Repair, new Circle(Vec2.Zero, 20), 10, 20);

        Assert.Equal(0.5, away.Return, 9);
        Assert.Equal(1, (away with { Wait = 0 }).Return);
        Assert.Equal(0, (away with { Wait = 20 }).Return);
    }

    [Fact]
    public void A_fight_takes_the_pickup_the_ship_flies_into_and_reports_it()
    {
        var arena = TestArenas.Open with { Pickups = Rules };
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], [], Rules);
        fight = fight with { Ship = fight.Ship with { Hull = 50, Motion = new ShipState(new Vec2(-100, 0), Vec2.Zero, 0) } };

        var step = fight.Step(ShipInput.None, new WeaponInput(false, Vec2.Zero), Parameters, arena, Step);

        Assert.Equal([new PickupTaken(1, PickupKind.Repair, new Vec2(-100, 0), 25)], step.Taken);
        Assert.Equal(75, step.Fight.Ship.Hull);
        Assert.False(step.Fight.Pickups[1].IsReady);
        Assert.True(step.Fight.Pickups[0].IsReady);
        Assert.Equal([new SoundCue(FightSounds.RepairPickup, new Vec2(-100, 0))], FightSounds.Of(step, 20));
    }
}
