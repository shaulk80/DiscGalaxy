namespace DiscGalaxy.Core;

/// <summary>
/// Draws a random fight from a seed (<see cref="RandomFight.Draw"/>): first how many of each kind, then where each
/// kind's group starts. The same seed and data always give the same fight.
/// </summary>
internal static class RandomDraw
{
    /// <summary>Random spots tried for a group before the draw gives up.</summary>
    private const int Tries = 200;

    public static Result<IReadOnlyList<EnemyPlacement>> Enemies(RandomFight fight, int seed, ArenaLayout arena, EnemyCatalog catalog)
    {
        var state = SplitMix.Mix((ulong)seed);
        var counts = Counts(fight, catalog, ref state);
        var placed = new List<EnemyPlacement>();
        foreach (var kind in fight.Kinds.Where(kind => counts[kind.Enemy] > 0))
        {
            var placement = Place(fight, kind.Enemy, counts[kind.Enemy], placed, arena, catalog, ref state);
            if (placement is null)
            {
                return Result<IReadOnlyList<EnemyPlacement>>.Fail($"seed {seed} found no clear start for {counts[kind.Enemy]} of '{kind.Enemy}' in {Tries} tries.");
            }

            placed.Add(placement);
        }

        return Result<IReadOnlyList<EnemyPlacement>>.Ok(placed);
    }

    /// <summary>
    /// How many of each kind: one at a time, a kind picked evenly from those below their most whose cost fits what is
    /// left of the budget, until none fits.
    /// </summary>
    private static Dictionary<string, int> Counts(RandomFight fight, EnemyCatalog catalog, ref ulong state)
    {
        var counts = fight.Kinds.ToDictionary(kind => kind.Enemy, _ => 0);
        var left = fight.Budget;
        while (true)
        {
            var fitting = fight.Kinds.Where(kind => counts[kind.Enemy] < kind.Most && Cost(kind, catalog) <= left).ToList();
            if (fitting.Count == 0)
            {
                return counts;
            }

            var pick = fitting[Math.Min((int)(SplitMix.NextUnit(ref state) * fitting.Count), fitting.Count - 1)];
            counts[pick.Enemy]++;
            left -= Cost(pick, catalog);
        }
    }

    /// <summary>The kind's cost; a kind without one (refused by the data checks) never fits.</summary>
    private static double Cost(RandomKind kind, EnemyCatalog catalog)
    {
        return catalog.Find(kind.Enemy)?.Cost ?? double.PositiveInfinity;
    }

    /// <summary>A start for the group at a random spot that the data checks accept and that keeps clear of the groups placed before; null when no try found one.</summary>
    private static EnemyPlacement? Place(RandomFight fight, string enemy, int count, IReadOnlyList<EnemyPlacement> placed, ArenaLayout arena, EnemyCatalog catalog, ref ulong state)
    {
        for (var attempt = 0; attempt < Tries; attempt++)
        {
            var direction = Vec2.FromAngle(SplitMix.NextUnit(ref state) * Math.Tau);
            var distance = fight.Nearest + (SplitMix.NextUnit(ref state) * (fight.Farthest - fight.Nearest));
            var middle = direction * distance;
            var placement = new EnemyPlacement(enemy, middle.X, middle.Y, count, fight.Spread);
            if (placement.Error("random", arena, catalog) is null && placed.All(other => KeepsApart(fight, placement, other, catalog)))
            {
                return placement;
            }
        }

        return null;
    }

    /// <summary>True when every start of the one group is at least <see cref="RandomFight.Apart"/> from every start of the other, and their hull circles do not touch.</summary>
    private static bool KeepsApart(RandomFight fight, EnemyPlacement one, EnemyPlacement other, EnemyCatalog catalog)
    {
        var reaches = Reach(one, catalog) + Reach(other, catalog);
        var least = Math.Max(fight.Apart, reaches);
        return one.Starts.All(start => other.Starts.All(otherStart => (start - otherStart).Length >= least));
    }

    private static double Reach(EnemyPlacement placement, EnemyCatalog catalog)
    {
        return catalog.Find(placement.Enemy)?.HullShape.Reach ?? 0;
    }
}
