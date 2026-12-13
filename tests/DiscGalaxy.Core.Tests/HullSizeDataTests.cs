using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The hull size of decision 0017 (2x the stage 0 hulls) in game/data, against the values tied to it: what keeps hulls
/// apart and what must reach past a hull grows with the hulls.
/// </summary>
public class HullSizeDataTests
{
    private const string Pirate = "pirate";

    [Fact]
    public void Drones_that_hold_still_start_apart()
    {
        var still = GameDataFiles.Arena().Drones.Where(drone => drone.Patrol is null).ToList();

        var overlapping = still
            .SelectMany((drone, index) => still.Skip(index + 1).Where(other => (other.Start - drone.Start).Length <= drone.Radius + other.Radius).Select(other => $"({drone.X}, {drone.Y}) and ({other.X}, {other.Y})"))
            .ToList();

        Assert.Empty(overlapping);
    }

    /// <summary>Pirates keep apart and start apart by more than two of their hulls' reach, so their hulls do not overlap.</summary>
    [Fact]
    public void Pirates_keep_and_start_apart_past_their_hulls()
    {
        var pirate = GameDataFiles.Enemy(Pirate);
        var rows = GameDataFiles.Fights().Fights.SelectMany(fight => fight.Enemies ?? []).Where(placement => placement.Enemy == Pirate && placement.Count > 1).ToList();
        var touching = 2 * pirate.HullShape.Reach;

        Assert.True(pirate.Passes!.Spacing > touching, $"spacing {pirate.Passes.Spacing}, two hulls {touching}");
        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.True(row.Spread > touching, $"spread {row.Spread}, two hulls {touching}"));
    }

    [Fact]
    public void The_gunship_shield_covers_its_nose_and_leaves_its_flanks_open()
    {
        var gunship = GameDataFiles.Enemy("brakk-gunship");
        var shield = gunship.FrontShield!;
        var atRest = new ShipState(Vec2.Zero, Vec2.Zero, 0);
        var nose = gunship.HullShape.Corners.MaxBy(corner => corner.X);

        Assert.True(shield.Covers(atRest, nose), $"nose {nose}");
        Assert.False(shield.Covers(atRest, new Vec2(0, 1)), "right flank");
        Assert.False(shield.Covers(atRest, new Vec2(0, -1)), "left flank");
    }
}
