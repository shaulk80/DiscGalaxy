using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The "rustborn-raider" fight of game/data/fights.json, flown for a minute at 60 steps a second with the game's ship,
/// arena and raider, the ship's hull made too large to lose and its guns silent: the raider keeps up the pressure on a
/// ship that stays, circles or flees (M7 task 9).
/// </summary>
public class RaidPressureTests
{
    private const double Step = 1.0 / 60;

    private const int Steps = 60 * 60;

    /// <summary>The longest a hold may stay beyond the rush range once the opening hold is over.</summary>
    private const double LongestHoldOutOfRange = 3;

    /// <summary>
    /// It strikes a ship that stays, circles or flees at full thrust several times a minute; one that flees with the
    /// afterburner is struck less often, once its energy runs low. With the rush ending at its first miss or after 3 s,
    /// a fleeing ship was never struck.
    /// </summary>
    [Theory]
    [InlineData(RaidFlight.Still, 6)]
    [InlineData(RaidFlight.Circle, 6)]
    [InlineData(RaidFlight.Flee, 4)]
    [InlineData(RaidFlight.FleeWithAfterburner, 3)]
    public void It_strikes_a_ship_that_stays_circles_or_flees(RaidFlight flight, int fewestStrikes)
    {
        var run = Fly(flight);

        Assert.True(run.Strikes >= fewestStrikes, $"{run.Strikes} strikes in a minute");
    }

    /// <summary>It retreats only after a strike: a rush that misses or runs out ends in a regroup and a new signal.</summary>
    [Theory]
    [InlineData(RaidFlight.Still)]
    [InlineData(RaidFlight.Circle)]
    [InlineData(RaidFlight.Flee)]
    [InlineData(RaidFlight.FleeWithAfterburner)]
    public void It_retreats_only_after_a_strike(RaidFlight flight)
    {
        var run = Fly(flight);

        Assert.Equal(run.Strikes, run.Retreats);
    }

    /// <summary>
    /// Holding, it follows the ship at its hold distance: once the opening hold is over, it is never beyond the rush
    /// range for more than 3 s at a time, so it does not drop out of the fight. It is only 80 px/s faster than the
    /// ship, so a ship fleeing straight away takes a few seconds to catch up with.
    /// </summary>
    [Theory]
    [InlineData(RaidFlight.Still)]
    [InlineData(RaidFlight.Circle)]
    [InlineData(RaidFlight.Flee)]
    [InlineData(RaidFlight.FleeWithAfterburner)]
    public void Holding_it_keeps_within_the_rush_range(RaidFlight flight)
    {
        var run = Fly(flight);

        Assert.True(run.LongestHoldOutOfRange <= LongestHoldOutOfRange, $"{run.LongestHoldOutOfRange:0.00} s beyond the rush range in a hold");
    }

    private static RaidRun Fly(RaidFlight flight)
    {
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == "rustborn-raider");
        var fight = Fight.Start(ship, [], plan.Targets(arena, GameDataFiles.Enemies()).Value!);
        var run = new RaidRun(0, 0, 0, 0, false);
        for (var step = 0; step < Steps; step++)
        {
            var before = (Enemy)fight.Targets[0];
            var next = fight.Step(Input(flight, fight.Ship.Motion, before, arena), WeaponInput.None, ship, arena, Step);
            fight = next.Fight;
            run = run.After(before, (Enemy)fight.Targets[0], fight.Ship.Motion, next.Strikers.Count);
        }

        return run;
    }

    private static ShipInput Input(RaidFlight flight, ShipState ship, Enemy raider, ArenaLayout arena)
    {
        return flight switch
        {
            RaidFlight.Still => ShipInput.None,
            RaidFlight.Circle => ShipInput.None with { Thrust = 1, Turn = 0.2 },
            _ => Fleeing(ship, raider, arena) with { Afterburner = flight == RaidFlight.FleeWithAfterburner },
        };
    }

    /// <summary>Full thrust away from the raider; past two thirds of the arena's radius, along the wall and a little inward.</summary>
    private static ShipInput Fleeing(ShipState ship, Enemy raider, ArenaLayout arena)
    {
        var away = ship.Position - raider.Position;
        var desired = away;
        var fromCenter = ship.Position.Length;
        if (fromCenter > arena.Radius * 2 / 3)
        {
            var along = new Vec2(-ship.Position.Y, ship.Position.X);
            var wallward = along.Dot(away) >= 0 ? along : along * -1;
            desired = wallward + (ship.Position * (-0.3 * wallward.Length / fromCenter));
        }

        var gap = Math.Atan2(desired.Y, desired.X) - ship.Heading;
        var turn = Math.Atan2(Math.Sin(gap), Math.Cos(gap)) * 3;
        return ShipInput.None with { Thrust = 1, Turn = Math.Clamp(turn, -1, 1) };
    }

    /// <summary>
    /// Strikes and retreats so far, the longest time in a hold beyond the rush range once the first signal came, the
    /// current such time, and whether the first signal came.
    /// </summary>
    private sealed record RaidRun(int Strikes, int Retreats, double LongestHoldOutOfRange, double HoldOutOfRange, bool Signaled)
    {
        public RaidRun After(Enemy before, Enemy after, ShipState ship, int strikes)
        {
            var raid = after.Kind.Raid!;
            var retreated = after.Raid.Phase == RaidPhase.Retreat && before.Raid.Phase != RaidPhase.Retreat;
            var signaled = Signaled || after.Raid.Phase == RaidPhase.Signal;
            var outOfRange = signaled && after.Raid.Phase == RaidPhase.Hold && (ship.Position - after.Position).Length > raid.RushRange;
            var holdOutOfRange = outOfRange ? HoldOutOfRange + Step : 0;
            return new RaidRun(
                Strikes + strikes,
                Retreats + (retreated ? 1 : 0),
                Math.Max(LongestHoldOutOfRange, holdOutOfRange),
                holdOutOfRange,
                signaled);
        }
    }
}
