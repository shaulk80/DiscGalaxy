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

    /// <summary>
    /// Pirates keep apart and start apart by more than two of their hulls' reach, so their hulls do not overlap. The run-in is
    /// left out above Easy: there they fly closer, so more of them fire on a pass (decision 0077).
    /// </summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void Pirates_keep_and_start_apart_past_their_hulls(Difficulty difficulty)
    {
        var pirate = ScriptedFights.EnemyAt(Pirate, difficulty);
        var spaced = pirate.Phases.Where(phase => difficulty == Difficulty.Easy || phase.RunIn is null).ToList();
        var rows = GameDataFiles.Fights().Fights.SelectMany(fight => fight.Enemies ?? []).Where(placement => placement.Enemy == Pirate && placement.Count > 1).ToList();
        var touching = 2 * pirate.HullShape.Reach;

        Assert.All(spaced, phase => Assert.True(Spacing(phase) > touching, $"{phase.Name}: spacing {Spacing(phase)}, two hulls {touching}"));
        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.True(row.Spread > touching, $"spread {row.Spread}, two hulls {touching}"));
    }

    private static double? Spacing(EnemyPhase phase)
    {
        return phase.RunIn?.Spacing ?? phase.BreakAway?.Spacing ?? phase.Regroup?.Spacing ?? phase.Flank?.Spacing;
    }
}
