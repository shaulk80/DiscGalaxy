using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One fight the loadout screen offers, an entry of the "fights" list of game/data/fights.json (decision 0011): the
/// practice drones of game/data/arena.json, enemies, or both, or enemies drawn at random (decision 0024). It must have
/// at least one target, or it could never be won, and its enemies must start apart from each other.
/// </summary>
/// <param name="Id">Its own id, such as "pirate".</param>
/// <param name="Name">How the fight list shows it.</param>
/// <param name="Drones">True to bring the practice drones and turrets of arena.json; left out, false.</param>
/// <param name="Enemies">The enemies and where they start; left out, none.</param>
/// <param name="Random">The rules of a random fight, which leaves out <paramref name="Drones"/> and <paramref name="Enemies"/>; left out, none.</param>
public sealed record FightPlan(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("drones")] bool Drones = false,
    [property: JsonPropertyName("enemies")] IReadOnlyList<EnemyPlacement>? Enemies = null,
    [property: JsonPropertyName("random")] RandomFight? Random = null)
{
    /// <summary>
    /// Random for a random fight, training when it brings the practice drones; otherwise single enemy or mixed, by how
    /// many kinds of enemy it brings.
    /// </summary>
    [JsonIgnore]
    public FightGroup Group
    {
        get
        {
            if (Random is not null)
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
    /// turrets, then each kind of enemy once, with the count of all its entries. A random fight lists each kind it may
    /// bring, with its most.
    /// </summary>
    public IReadOnlyList<RosterLine> Roster(ArenaLayout arena, EnemyCatalog catalog)
    {
        if (Random is not null)
        {
            return [.. Random.Kinds.Select(kind => new RosterLine(RosterShip.Enemy, kind.Most, catalog.Find(kind.Enemy), UpTo: true))];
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
    /// random fight, the enemies the seed draws, or an error when the draw found no clear start.
    /// </summary>
    /// <param name="seed">Decides a random fight (<see cref="RandomFight.Draw"/>); other fights leave it unused.</param>
    public Result<IReadOnlyList<ITarget>> Targets(ArenaLayout arena, EnemyCatalog catalog, int seed = 0)
    {
        if (Random is not null)
        {
            var drawn = Random.Draw(seed, arena, catalog);
            return drawn.Value is null
                ? Result<IReadOnlyList<ITarget>>.Fail($"Fight data: '{Id}' {drawn.Error}")
                : Result<IReadOnlyList<ITarget>>.Ok(EnemyTargets(drawn.Value, catalog));
        }

        var targets = new List<ITarget>();
        if (Drones)
        {
            targets.AddRange(arena.Drones.Select(placement => (ITarget)Drone.Start(placement)));
        }

        targets.AddRange(EnemyTargets(Enemies ?? [], catalog));
        return Result<IReadOnlyList<ITarget>>.Ok(targets);
    }

    /// <param name="name">How error messages name this entry, such as "fights[1]".</param>
    internal string? Error(string name, ArenaLayout arena, EnemyCatalog catalog)
    {
        if (Random is not null && (Drones || Enemies is not null))
        {
            return $"'{name}' must leave out 'drones' and 'enemies': a 'random' fight draws its enemies.";
        }

        var error = DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Text($"{name}.name", Name)
            ?? Random?.Error($"{name}.random", arena, catalog)
            ?? DataChecks.Entries($"{name}.enemies", Enemies ?? [], (placement, entry) => placement.Error(entry, arena, catalog));
        if (error is not null)
        {
            return error;
        }

        var hasTargets = Random is not null || (Drones && arena.Drones.Count > 0) || (Enemies?.Count ?? 0) > 0;
        if (!hasTargets)
        {
            return $"'{name}' must have a target: practice drones ('drones': true, with drones in arena data), 'enemies' or 'random'.";
        }

        return StartsApart(catalog) ? null : $"'{name}' must start its enemies apart: the circles around their hulls may not overlap.";
    }

    /// <summary>True when no two enemies start with the circles around their hulls overlapping.</summary>
    private bool StartsApart(EnemyCatalog catalog)
    {
        var enemies = EnemyTargets(Enemies ?? [], catalog).OfType<Enemy>().ToList();
        return !enemies.Where((enemy, index) => enemies.Skip(index + 1).Any(other => Touch(enemy, other))).Any();
    }

    /// <summary>Each placement's enemies at their starts, in order.</summary>
    private static IReadOnlyList<ITarget> EnemyTargets(IReadOnlyList<EnemyPlacement> placements, EnemyCatalog catalog)
    {
        var targets = new List<ITarget>();
        foreach (var placement in placements)
        {
            // Parsing refused unknown ids (FightList.Parse), so every kind is found.
            if (catalog.Find(placement.Enemy) is { } kind)
            {
                targets.AddRange(placement.Starts.Select(start => (ITarget)Enemy.Start(kind, start)));
            }
        }

        return targets;
    }

    private static bool Touch(Enemy one, Enemy other)
    {
        return (one.Position - other.Position).Length < one.Shape.Radius + other.Shape.Radius;
    }
}
