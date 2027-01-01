using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The gunship turns a little slower on Easy (decision 0075), so a new pilot learns there that its flank is the way in.</summary>
public class GunshipLevelsTests
{
    private const double Seconds = 60;

    private const double CircleRadius = 250;

    /// <summary>A circle of the balanced hull at full thrust gets round to the open hull on Easy; on the harder levels the nose keeps up with it.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, 0.15, 1)]
    [InlineData(Difficulty.Normal, 0, 0.05)]
    [InlineData(Difficulty.Hard, 0, 0.05)]
    public void A_ship_that_circles_it_finds_the_open_flank_on_easy(Difficulty difficulty, double leastOpen, double mostOpen)
    {
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };

        var steps = ScriptedFights.Flown("brakk-gunship", ship, difficulty, Seconds, fight => Circling(fight, ship));

        Assert.InRange(steps.Count(step => IsOpen(step.Fight)) / (double)steps.Count, leastOpen, mostOpen);
    }

    private static bool IsOpen(Fight fight)
    {
        var gunship = (Enemy)fight.Targets[0];
        return !gunship.Kind.FrontShield!.Covers(gunship.Motion, fight.Ship.Motion.Position);
    }

    /// <summary>Full thrust along a circle around the gunship, turning in when too far out and out when too near.</summary>
    private static ShipInput Circling(Fight fight, ShipParameters ship)
    {
        const double Correction = 200;
        var motion = fight.Ship.Motion;
        var offset = motion.Position - fight.Targets[0].Position;
        var outward = offset * (1 / offset.Length);
        var way = outward.Rotated(Math.PI / 2) + (outward * Math.Clamp((CircleRadius - offset.Length) / Correction, -1, 1));
        var gap = Math.IEEERemainder(way.Angle - motion.Heading, Math.Tau);
        return ShipInput.None with { Thrust = 1, Turn = Math.Clamp(gap / (ship.TurnRate * ScriptedFights.Step), -1, 1) };
    }
}
