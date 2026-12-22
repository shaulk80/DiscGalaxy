namespace DiscGalaxy.Core;

/// <summary>
/// Draws a random fight from a seed (<see cref="RandomFight.Draw"/>): first how many of each kind, then where each
/// kind's group starts (<see cref="GroupPlacer"/>). The same seed and data always give the same fight.
/// </summary>
internal static class RandomDraw
{
    public static Result<IReadOnlyList<EnemyPlacement>> Enemies(RandomFight fight, int seed, ArenaLayout arena, EnemyCatalog catalog)
    {
        var state = SplitMix.Mix((ulong)seed);
        var counts = Counts(fight, catalog, ref state);
        var groups = fight.Kinds
            .Where(kind => counts[kind.Enemy] > 0)
            .Select(kind => new EnemyGroup(kind.Enemy, counts[kind.Enemy], fight.Spread));
        var placed = GroupPlacer.Place(fight, groups, arena, catalog, ref state);
        return placed.IsSuccess ? placed : Result<IReadOnlyList<EnemyPlacement>>.Fail($"seed {seed} {placed.Error}");
    }

    /// <summary>
    /// How many of each kind: one pack at a time (<see cref="RandomKind.Pack"/>), a kind picked evenly from those whose
    /// next pack keeps to their most and fits what is left of the budget, until none fits.
    /// </summary>
    private static Dictionary<string, int> Counts(RandomFight fight, EnemyCatalog catalog, ref ulong state)
    {
        var counts = fight.Kinds.ToDictionary(kind => kind.Enemy, _ => 0);
        var left = fight.Budget;
        while (true)
        {
            var fitting = fight.Kinds.Where(kind => counts[kind.Enemy] + kind.Pack <= kind.Most && kind.PackCost(catalog) <= left).ToList();
            if (fitting.Count == 0)
            {
                return counts;
            }

            var pick = fitting[Math.Min((int)(SplitMix.NextUnit(ref state) * fitting.Count), fitting.Count - 1)];
            counts[pick.Enemy] += pick.Pack;
            left -= pick.PackCost(catalog);
        }
    }
}
