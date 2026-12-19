using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Raider"/> at the origin, nose east, moving on through its phases by 0.1 s against a ship
/// (hold 1 s at 300 px, signal 0.5 s within 400 px, rush at most 4 s and while it loses ground less than 0.3 s,
/// regroup 0.4 s, retreat at most 2 s; a retreat ends from 270 px).
/// </summary>
public class RaidPartsTests
{
    private static Enemy Next(string phase, double seconds, double shipX, double shipY = 0)
    {
        return Next(TestEnemies.InRaidPhase(phase, seconds), Vec2.Zero, new ShipState(new Vec2(shipX, shipY), Vec2.Zero, 0));
    }

    /// <summary>The raider after one step of its phases, before it flies.</summary>
    private static Enemy Next(PhaseState phase, Vec2 velocity, ShipState ship)
    {
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0, velocity, phase);
        return raider.Kind.Behavior!.Advanced(raider, TestEnemies.Alone(raider, ship, TestArenas.Open), 0.1);
    }

    /// <summary>
    /// A hold (1 s) or a regroup (0.4 s) ends in a signal once its time is up with the ship within 400 px; a signal
    /// ends in a rush after its time.
    /// </summary>
    [Theory]
    [InlineData("hold", 0.95, 350, "signal")]
    [InlineData("hold", 0.95, 450, "hold")]
    [InlineData("hold", 0.5, 350, "hold")]
    [InlineData("regroup", 0.35, 350, "signal")]
    [InlineData("regroup", 0.35, 450, "regroup")]
    [InlineData("regroup", 0.2, 350, "regroup")]
    [InlineData("signal", 0.45, 350, "rush")]
    [InlineData("signal", 0.3, 350, "signal")]
    public void It_holds_then_signals_then_rushes(string phase, double seconds, double shipX, string expected)
    {
        var next = Next(phase, seconds, shipX);

        Assert.Equal(expected, next.CurrentPhase?.Name);
        Assert.Equal(expected == phase ? seconds + 0.1 : 0, next.Phase.Seconds, 9);
    }

    /// <summary>
    /// A rush at 300 px/s goes on while the ship is ahead, past the 2 s of a retreat; it ends in a regroup, not a
    /// retreat, when the ship falls behind the nose (a miss) or its 4 s are up.
    /// </summary>
    [Theory]
    [InlineData(0.5, 200, 0, "rush")]
    [InlineData(0.5, 50, 200, "rush")]
    [InlineData(2.5, 200, 0, "rush")]
    [InlineData(0.5, -50, 0, "regroup")]
    [InlineData(3.95, 200, 0, "regroup")]
    public void A_rush_ends_in_a_regroup_when_it_misses_or_its_time_is_up(double seconds, double shipX, double shipY, string expected)
    {
        var ship = new ShipState(new Vec2(shipX, shipY), Vec2.Zero, 0);

        var next = Next(TestEnemies.InRaidPhase("rush", seconds), new Vec2(300, 0), ship);

        Assert.Equal(expected, next.CurrentPhase?.Name);
    }

    /// <summary>
    /// The ship 300 px ahead: flying away faster than the raider (an afterburner), the rush counts the time it loses
    /// ground and ends in a regroup after 0.3 s of it; slower, it gains again and the count starts over.
    /// </summary>
    [Theory]
    [InlineData(400, 0.1, "rush", 0.2)]
    [InlineData(400, 0.25, "regroup", 0)]
    [InlineData(300, 0.25, "regroup", 0)]
    [InlineData(200, 0.25, "rush", 0)]
    public void A_rush_that_loses_ground_ends_in_a_regroup(double shipSpeed, double losingSeconds, string expected, double losingAfter)
    {
        var ship = new ShipState(new Vec2(300, 0), new Vec2(shipSpeed, 0), 0);

        var next = Next(TestEnemies.InRaidPhase("rush", 1, losingSeconds), new Vec2(300, 0), ship);

        Assert.Equal(expected, next.CurrentPhase?.Name);
        Assert.Equal(losingAfter, next.Phase.LosingSeconds, 9);
    }

    /// <summary>A retreat ends in a hold once it is within a tenth of the hold distance of it (270 px), or when its time is up.</summary>
    [Theory]
    [InlineData(0.5, 200, "retreat")]
    [InlineData(0.5, 280, "hold")]
    [InlineData(1.95, 100, "hold")]
    public void A_retreat_ends_back_at_the_hold_distance(double seconds, double shipX, string expected)
    {
        Assert.Equal(expected, Next("retreat", seconds, shipX).CurrentPhase?.Name);
    }

    /// <summary>Back at its distance a retreat succeeds, even in its last step; short of it, it misses when its time is up.</summary>
    [Theory]
    [InlineData(1, 280, PhaseOutcome.Success)]
    [InlineData(2, 280, PhaseOutcome.Success)]
    [InlineData(2, 100, PhaseOutcome.Miss)]
    [InlineData(1, 100, PhaseOutcome.Going)]
    public void A_retreat_tells_its_success_from_its_miss(double seconds, double shipX, PhaseOutcome expected)
    {
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0, phase: TestEnemies.InRaidPhase("retreat", seconds));
        var around = TestEnemies.Alone(raider, new ShipState(new Vec2(shipX, 0), Vec2.Zero, 0), TestArenas.Open);

        Assert.Equal(expected, raider.CurrentPhase?.Part?.Outcome(raider, around));
    }

    /// <summary>The nose glows through the signal and stays full through the rush; it is dark in a hold, a retreat and a regroup.</summary>
    [Theory]
    [InlineData("hold", 0.5, 0)]
    [InlineData("signal", 0.25, 0.5)]
    [InlineData("rush", 0.1, 1)]
    [InlineData("retreat", 0.1, 0)]
    [InlineData("regroup", 0.1, 0)]
    public void The_signal_shows_as_the_nose_glow(string phase, double seconds, double glow)
    {
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0, phase: TestEnemies.InRaidPhase(phase, seconds));

        Assert.Equal(glow, raider.WindUpFraction, 9);
    }

    /// <summary>
    /// A kind with a gun can rush too: its nose glows through the rush with the gun idle, and it rushes at the point
    /// where it meets the ship at its own top speed, not at its rounds': onto a ship 300 px east that flies south at
    /// 200 px/s, the raider's way there leads 200 px south of the ship.
    /// </summary>
    [Fact]
    public void An_enemy_with_a_gun_can_use_the_rush()
    {
        var armed = TestEnemies.Raider with { Gun = TestEnemies.Fighter.Gun };
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0, phase: TestEnemies.InRaidPhase("rush", 1));
        var ship = new ShipState(new Vec2(300, 0), new Vec2(0, 200), 0);
        var withGun = raider with { Kind = armed };

        var input = TestEnemies.Rush.Steer(withGun, TestEnemies.Alone(withGun, ship, TestArenas.Open), 1);

        Assert.Equal(1, withGun.WindUpFraction);
        Assert.Equal(Math.Atan2(200, 300) / TestEnemies.Raider.Flight.TurnRate, input.Turn, 9);
    }
}
