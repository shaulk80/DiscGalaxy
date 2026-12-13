using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The Brakk gunship's hull and shield in game/data (decisions 0026 and M7 task 8b): the hull is widest where the
/// shield ends and tapers behind it, so a shot from ahead meets only the shield and the tail is open from abeam and
/// behind.
/// </summary>
public class GunshipHullDataTests
{
    private const double Step = 0.1;
    private const double RoundSpeed = 10000;
    private const double SweepStep = 2;

    private static readonly EnemyKind Gunship = GameDataFiles.Enemy("brakk-gunship");

    [Fact]
    public void The_shield_covers_the_nose_and_leaves_the_flanks_open()
    {
        var shield = Gunship.FrontShield!;
        var atRest = new ShipState(Vec2.Zero, Vec2.Zero, 0);
        var nose = Gunship.HullShape.Corners.MaxBy(corner => corner.X);

        Assert.True(shield.Covers(atRest, nose), $"nose {nose}");
        Assert.False(shield.Covers(atRest, new Vec2(0, 1)), "right flank");
        Assert.False(shield.Covers(atRest, new Vec2(0, -1)), "left flank");
    }

    /// <summary>
    /// Parallel rounds from the angle off the nose, 2 px apart across the whole hull, as from a ship far away: the share
    /// of those that meet the hull which meet it where it is open. From up to 0.3 rad (17 degrees) off the nose none
    /// does; from abeam at least half do (the side of the nose is shielded); from behind nearly all do (the shield
    /// reaches a little past the widest corners, so it covers them).
    /// </summary>
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0.3, 0, 0)]
    [InlineData(-0.3, 0, 0)]
    [InlineData(Math.PI / 2, 0.5, 1)]
    [InlineData(-Math.PI / 2, 0.5, 1)]
    [InlineData(Math.PI, 0.9, 1)]
    public void Rounds_from_ahead_meet_only_the_shield_and_from_abeam_or_behind_mostly_the_open_hull(double angle, double leastOpen, double mostOpen)
    {
        var targets = Sweep(angle).Select(round => RoundFlight.Step([round], [GunshipAtOrigin()], TestArenas.Open, Step))
            .SelectMany(resolved => resolved.Hits)
            .Select(hit => hit.Target)
            .ToList();
        var open = (double)targets.Count(target => target == HitTarget.Target) / targets.Count;

        Assert.NotEmpty(targets);
        Assert.InRange(open, leastOpen, mostOpen);
    }

    private static IEnumerable<Round> Sweep(double angle)
    {
        var from = Vec2.FromAngle(angle);
        var across = Vec2.FromAngle(angle + (Math.PI / 2));
        var reach = Gunship.HullShape.Reach;
        for (var offset = -reach; offset <= reach; offset += SweepStep)
        {
            yield return new Round((from * (2 * reach)) + (across * offset), from * -RoundSpeed, 1, 1);
        }
    }

    private static Enemy GunshipAtOrigin()
    {
        return new Enemy(Gunship, new ShipState(Vec2.Zero, Vec2.Zero, 0), Gunship.HullPoints);
    }
}
