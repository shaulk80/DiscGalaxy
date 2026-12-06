using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Raider"/> at the origin, nose east, moving its raid cycle on by 0.1 s against a still
/// ship (hold 1 s at 300 px, signal 0.5 s within 400 px, rush or retreat at most 2 s; a retreat ends from 270 px).
/// </summary>
public class RaidCycleTests
{
    private static RaidState Next(RaidPhase phase, double seconds, double shipX, double shipY = 0)
    {
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0, raid: new RaidState(phase, seconds));
        var ship = new ShipState(new Vec2(shipX, shipY), Vec2.Zero, 0);
        return RaidCycle.Next(raider, TestEnemies.Raid, ship, 0.1);
    }

    /// <summary>A hold ends in a signal once its time is up with the ship within the rush range; a signal ends in a rush after its time.</summary>
    [Theory]
    [InlineData(RaidPhase.Hold, 0.95, 350, RaidPhase.Signal)]
    [InlineData(RaidPhase.Hold, 0.95, 450, RaidPhase.Hold)]
    [InlineData(RaidPhase.Hold, 0.5, 350, RaidPhase.Hold)]
    [InlineData(RaidPhase.Signal, 0.45, 350, RaidPhase.Rush)]
    [InlineData(RaidPhase.Signal, 0.3, 350, RaidPhase.Signal)]
    public void It_holds_then_signals_then_rushes(RaidPhase phase, double seconds, double shipX, RaidPhase expected)
    {
        var next = Next(phase, seconds, shipX);

        Assert.Equal(expected, next.Phase);
        Assert.Equal(expected == phase ? seconds + 0.1 : 0, next.Seconds, 9);
    }

    /// <summary>A rush goes on while the ship is ahead; it ends when the ship falls behind the nose (a miss) or its time is up.</summary>
    [Theory]
    [InlineData(0.5, 200, 0, RaidPhase.Rush)]
    [InlineData(0.5, 50, 200, RaidPhase.Rush)]
    [InlineData(0.5, -50, 0, RaidPhase.Retreat)]
    [InlineData(1.95, 200, 0, RaidPhase.Retreat)]
    public void A_rush_ends_when_it_misses_or_its_time_is_up(double seconds, double shipX, double shipY, RaidPhase expected)
    {
        Assert.Equal(expected, Next(RaidPhase.Rush, seconds, shipX, shipY).Phase);
    }

    /// <summary>A retreat ends in a hold once it is within a tenth of the hold distance of it (270 px), or when its time is up.</summary>
    [Theory]
    [InlineData(0.5, 200, RaidPhase.Retreat)]
    [InlineData(0.5, 280, RaidPhase.Hold)]
    [InlineData(1.95, 100, RaidPhase.Hold)]
    public void A_retreat_ends_back_at_the_hold_distance(double seconds, double shipX, RaidPhase expected)
    {
        Assert.Equal(expected, Next(RaidPhase.Retreat, seconds, shipX).Phase);
    }

    /// <summary>The nose glows through the signal and stays full through the rush; it is dark in a hold and a retreat.</summary>
    [Theory]
    [InlineData(RaidPhase.Hold, 0.5, 0)]
    [InlineData(RaidPhase.Signal, 0.25, 0.5)]
    [InlineData(RaidPhase.Rush, 0.1, 1)]
    [InlineData(RaidPhase.Retreat, 0.1, 0)]
    public void The_signal_shows_as_the_nose_glow(RaidPhase phase, double seconds, double glow)
    {
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0, raid: new RaidState(phase, seconds));

        Assert.Equal(glow, raider.WindUpFraction, 9);
    }
}
