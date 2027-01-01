namespace DiscGalaxy.Core;

/// <summary>
/// Draws where groups of enemies start: each at a random spot within its rules (<see cref="IGroupStarts"/>), clear of
/// the wall, the asteroids, a star's heat, the ship and the groups placed before it. The distances count from the ship; an arena with a
/// <see cref="ArenaLayout.Start"/> of its own also brings its own rules, which then count instead of the fight's.
/// </summary>
internal static class GroupPlacer
{
    /// <summary>Random spots tried for a group before the draw gives up.</summary>
    private const int Tries = 200;

    /// <summary>The checks of the rules themselves.</summary>
    /// <param name="name">How error messages name the object that holds them, such as "fights[8].random".</param>
    public static string? Error(string name, IGroupStarts rules, ArenaLayout arena)
    {
        return DataChecks.Positive($"{name}.nearest", rules.Nearest)
            ?? DataChecks.AtLeast($"{name}.farthest", rules.Farthest, rules.Nearest)
            ?? (rules.Farthest < arena.Radius ? null : $"'{name}.farthest' must be less than the arena's radius.")
            ?? DataChecks.NonNegative($"{name}.apart", rules.Apart);
    }

    /// <summary>A start for every group, in their order, or an error when one found none; advances the random state.</summary>
    /// <param name="rules">The fight's own rules, for an arena without any.</param>
    public static Result<IReadOnlyList<EnemyPlacement>> Place(IGroupStarts rules, IEnumerable<EnemyGroup> groups, ArenaLayout arena, EnemyCatalog catalog, ref ulong state)
    {
        var placed = new List<EnemyPlacement>();
        foreach (var group in groups)
        {
            var placement = PlaceOne(arena.Start ?? rules, group, placed, arena, catalog, ref state);
            if (placement is null)
            {
                return Result<IReadOnlyList<EnemyPlacement>>.Fail($"found no clear start for {group.Count} of '{group.Enemy}' in {Tries} tries.");
            }

            placed.Add(placement);
        }

        return Result<IReadOnlyList<EnemyPlacement>>.Ok(placed);
    }

    /// <summary>A start for the group at a random spot that the data checks accept and that keeps clear of the groups placed before; null when no try found one.</summary>
    private static EnemyPlacement? PlaceOne(IGroupStarts rules, EnemyGroup group, IReadOnlyList<EnemyPlacement> placed, ArenaLayout arena, EnemyCatalog catalog, ref ulong state)
    {
        for (var attempt = 0; attempt < Tries; attempt++)
        {
            var direction = Vec2.FromAngle(SplitMix.NextUnit(ref state) * Math.Tau);
            var distance = rules.Nearest + (SplitMix.NextUnit(ref state) * (rules.Farthest - rules.Nearest));
            var middle = arena.ShipStart + (direction * distance);
            var placement = new EnemyPlacement(group.Enemy, middle.X, middle.Y, group.Count, group.Spread);
            if (placement.Error("group", arena, catalog) is null && placed.All(other => KeepsApart(rules, placement, other, catalog)))
            {
                return placement;
            }
        }

        return null;
    }

    /// <summary>True when every start of the one group is at least <see cref="IGroupStarts.Apart"/> from every start of the other, and their hull circles do not touch.</summary>
    private static bool KeepsApart(IGroupStarts rules, EnemyPlacement one, EnemyPlacement other, EnemyCatalog catalog)
    {
        var reaches = Reach(one, catalog) + Reach(other, catalog);
        var least = Math.Max(rules.Apart, reaches);
        return one.Starts.All(start => other.Starts.All(otherStart => (start - otherStart).Length >= least));
    }

    private static double Reach(EnemyPlacement placement, EnemyCatalog catalog)
    {
        return catalog.Find(placement.Enemy)?.HullShape.Reach ?? 0;
    }
}
