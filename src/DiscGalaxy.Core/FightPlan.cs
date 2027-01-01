using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One fight the loadout screen offers, an entry of the "fights" list of game/data/fights.json (decision 0011): the
/// practice drones of an arena file (game/data/arenas), enemies, or both, enemies drawn at random (decision 0024), or
/// the player's own lineup (decision 0053). It must have at least one target, or it could never be won, and its enemies
/// must start apart from each other.
/// </summary>
/// <param name="Id">Its own id, such as "pirate".</param>
/// <param name="Name">How the fight list shows it.</param>
/// <param name="Drones">True to bring the practice drones and turrets of the arena; left out, false.</param>
/// <param name="Enemies">The enemies and where they start; left out, none.</param>
/// <param name="Random">The rules of a random fight, which leaves out <paramref name="Drones"/> and <paramref name="Enemies"/>; left out, none.</param>
/// <param name="Custom">The rules of the custom fight, which leaves out all the others; left out, none.</param>
public sealed record FightPlan(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("drones")] bool Drones = false,
    [property: JsonPropertyName("enemies")] IReadOnlyList<EnemyPlacement>? Enemies = null,
    [property: JsonPropertyName("random")] RandomFight? Random = null,
    [property: JsonPropertyName("custom")] CustomFight? Custom = null)
{
    /// <summary>How many seeds the data check draws in an arena that draws the starts.</summary>
    private const int CheckedSeeds = 20;

    /// <summary>True when a seed decides where its enemies start in every arena, so each launch needs a new one.</summary>
    [JsonIgnore]
    public bool HasRandomStarts => Random is not null || Custom is not null;

    /// <summary>True when a seed decides where its enemies start in this arena: also those of a fight with fixed starts, where the arena draws them around the ship (<see cref="ArenaLayout.Start"/>).</summary>
    public bool NeedsSeed(ArenaLayout arena)
    {
        return HasRandomStarts || (arena.Start is not null && Enemies is { Count: > 0 });
    }

    /// <summary>
    /// Random for a random fight and the custom fight, training when it brings the practice drones; otherwise single enemy or mixed, by how
    /// many kinds of enemy it brings.
    /// </summary>
    [JsonIgnore]
    public FightGroup Group
    {
        get
        {
            if (HasRandomStarts)
            {
                return FightGroup.Random;
            }

            if (Drones)
            {
                return FightGroup.Training;
            }

            var kinds = (Enemies ?? []).Select(placement => placement.Enemy).Distinct().Count();
            return kinds > 1 ? FightGroup.Mixed : FightGroup.SingleEnemy;
        }
    }

    /// <summary>
    /// What the fight brings and how many, in the order of <see cref="Targets"/>: the practice drones, the practice
    /// turrets, then each kind of enemy once, with the count of all its entries. A random fight and the custom fight list
    /// each kind they may bring, with its most.
    /// </summary>
    public IReadOnlyList<RosterLine> Roster(ArenaLayout arena, EnemyCatalog catalog)
    {
        IReadOnlyList<IDrawnKind>? drawn = Random is null ? Custom?.Kinds : Random.Kinds;
        if (drawn is not null)
        {
            return [.. drawn.Select(kind => new RosterLine(RosterShip.Enemy, kind.Most, catalog.Find(kind.Enemy), UpTo: true))];
        }

        var lines = new List<RosterLine>();
        if (Drones)
        {
            var turrets = arena.Drones.Count(placement => placement.Gun is not null);
            lines.Add(new RosterLine(RosterShip.Drone, arena.Drones.Count - turrets));
            lines.Add(new RosterLine(RosterShip.Turret, turrets));
        }

        foreach (var entries in (Enemies ?? []).GroupBy(placement => placement.Enemy))
        {
            // Parsing refused unknown ids (FightList.Parse), so every kind is found.
            if (catalog.Find(entries.Key) is { } kind)
            {
                lines.Add(new RosterLine(RosterShip.Enemy, entries.Sum(placement => placement.Count), kind));
            }
        }

        return [.. lines.Where(line => line.Count > 0)];
    }

    /// <summary>
    /// The fight's targets at their start: the drones first, if it brings them, then the enemies in their order; for a
    /// random fight, the enemies the seed draws, for the custom fight the lineup's at the starts the seed draws, or an
    /// error when the draw found no clear start.
    /// </summary>
    /// <param name="seed">Decides a fight with random starts (<see cref="NeedsSeed"/>); other fights leave it unused.</param>
    /// <param name="lineup">The enemies picked for the custom fight, or null for those it starts a session with; other fights leave it unused.</param>
    public Result<IReadOnlyList<ITarget>> Targets(ArenaLayout arena, EnemyCatalog catalog, int seed = 0, Lineup? lineup = null)
    {
        var placed = Random?.Draw(seed, arena, catalog)
            ?? Custom?.Draw(lineup ?? Custom.StartingLineup(catalog), seed, arena, catalog)
            ?? Placed(seed, arena, catalog);
        if (placed.Value is null)
        {
            return Result<IReadOnlyList<ITarget>>.Fail($"Fight data: '{Id}' {placed.Error}");
        }

        var targets = new List<ITarget>();
        if (Drones)
        {
            targets.AddRange(arena.Drones.Select(placement => (ITarget)Drone.Start(placement)));
        }

        targets.AddRange(EnemyTargets(placed.Value, catalog, arena.ShipStart));
        return Result<IReadOnlyList<ITarget>>.Ok(targets);
    }

    /// <param name="name">How error messages name this entry, such as "fights[1]".</param>
    internal string? Error(string name, ArenaLayout arena, EnemyCatalog catalog)
    {
        if (Random is not null && (Drones || Enemies is not null))
        {
            return $"'{name}' must leave out 'drones' and 'enemies': a 'random' fight draws its enemies.";
        }

        if (Custom is not null && (Drones || Enemies is not null || Random is not null))
        {
            return $"'{name}' must leave out 'drones', 'enemies' and 'random': the player picks the enemies of a 'custom' fight.";
        }

        var error = DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Text($"{name}.name", Name)
            ?? Random?.Error($"{name}.random", arena, catalog)
            ?? Custom?.Error($"{name}.custom", arena, catalog)
            ?? DataChecks.Entries($"{name}.enemies", Enemies ?? [], (placement, entry) => arena.Start is null ? placement.Error(entry, arena, catalog) : placement.ValuesError(entry, catalog))
            ?? DrawError(name, arena, catalog);
        if (error is not null)
        {
            return error;
        }

        var hasTargets = HasRandomStarts || (Drones && arena.Drones.Count > 0) || (Enemies?.Count ?? 0) > 0;
        if (!hasTargets)
        {
            return $"'{name}' must have a target: practice drones ('drones': true, with drones in arena data), 'enemies', 'random' or 'custom'.";
        }

        return StartsApart(catalog) ? null : $"'{name}' must start its enemies apart: the circles around their hulls may not overlap.";
    }

    /// <summary>The enemies of a fight that lists them: at their own places, or in an arena with a start of its own at places the seed draws around the ship.</summary>
    private Result<IReadOnlyList<EnemyPlacement>> Placed(int seed, ArenaLayout arena, EnemyCatalog catalog)
    {
        var enemies = Enemies ?? [];
        if (arena.Start is not { } start)
        {
            return Result<IReadOnlyList<EnemyPlacement>>.Ok(enemies);
        }

        var state = SplitMix.Mix((ulong)seed);
        return GroupPlacer.Place(start, enemies.Select(placement => new EnemyGroup(placement.Enemy, placement.Count, placement.Spread)), arena, catalog, ref state);
    }

    /// <summary>Draws the listed enemies for a few seeds, so an arena that leaves no room for them is refused when read; a random and the custom fight check that themselves.</summary>
    private string? DrawError(string name, ArenaLayout arena, EnemyCatalog catalog)
    {
        var failed = Enumerable.Range(0, CheckedSeeds).Select(seed => Placed(seed, arena, catalog)).FirstOrDefault(draw => !draw.IsSuccess);
        return failed is null ? null : $"'{name}': {failed.Error}";
    }

    /// <summary>True when no two enemies start with the circles around their hulls overlapping.</summary>
    private bool StartsApart(EnemyCatalog catalog)
    {
        var enemies = EnemyTargets(Enemies ?? [], catalog, Vec2.Zero).OfType<Enemy>().ToList();
        return !enemies.Where((enemy, index) => enemies.Skip(index + 1).Any(other => Touch(enemy, other))).Any();
    }

    /// <summary>Each placement's enemies at their starts, in order.</summary>
    private static IReadOnlyList<ITarget> EnemyTargets(IReadOnlyList<EnemyPlacement> placements, EnemyCatalog catalog, Vec2 shipStart)
    {
        var targets = new List<ITarget>();
        foreach (var placement in placements)
        {
            // Parsing refused unknown ids (FightList.Parse), so every kind is found.
            if (catalog.Find(placement.Enemy) is { } kind)
            {
                targets.AddRange(placement.Starts.Select(start => (ITarget)Enemy.Start(kind, start, shipStart)));
            }
        }

        return targets;
    }

    private static bool Touch(Enemy one, Enemy other)
    {
        return (one.Position - other.Position).Length < one.Shape.Radius + other.Shape.Radius;
    }
}
