using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One fight the loadout screen offers, an entry of the "fights" list of game/data/fights.json (decision 0011): the
/// practice drones of game/data/arena.json, enemies, or both. It must have at least one target, or it could never
/// be won, and its enemies must start apart from each other.
/// </summary>
/// <param name="Id">Its own id, such as "pirate".</param>
/// <param name="Name">How the fight list shows it.</param>
/// <param name="Drones">True to bring the practice drones and turrets of arena.json; left out, false.</param>
/// <param name="Enemies">The enemies and where they start; left out, none.</param>
public sealed record FightPlan(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("drones")] bool Drones = false,
    [property: JsonPropertyName("enemies")] IReadOnlyList<EnemyPlacement>? Enemies = null)
{
    /// <summary>Training when it brings the practice drones; otherwise single enemy or mixed, by how many kinds of enemy it brings.</summary>
    [JsonIgnore]
    public FightGroup Group
    {
        get
        {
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
    /// turrets, then each kind of enemy once, with the count of all its entries.
    /// </summary>
    public IReadOnlyList<RosterLine> Roster(ArenaLayout arena, EnemyCatalog catalog)
    {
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

    /// <summary>The fight's targets at their start: the drones first, if it brings them, then the enemies in their order.</summary>
    public IReadOnlyList<ITarget> Targets(ArenaLayout arena, EnemyCatalog catalog)
    {
        var targets = new List<ITarget>();
        if (Drones)
        {
            targets.AddRange(arena.Drones.Select(placement => (ITarget)Drone.Start(placement)));
        }

        foreach (var placement in Enemies ?? [])
        {
            // Parsing refused unknown ids (FightList.Parse), so every kind is found.
            if (catalog.Find(placement.Enemy) is { } kind)
            {
                targets.AddRange(placement.Starts.Select(start => (ITarget)Enemy.Start(kind, start)));
            }
        }

        return targets;
    }

    /// <param name="name">How error messages name this entry, such as "fights[1]".</param>
    internal string? Error(string name, ArenaLayout arena, EnemyCatalog catalog)
    {
        var error = DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Text($"{name}.name", Name)
            ?? DataChecks.Entries($"{name}.enemies", Enemies ?? [], (placement, entry) => placement.Error(entry, arena, catalog));
        if (error is not null)
        {
            return error;
        }

        var hasTargets = (Drones && arena.Drones.Count > 0) || (Enemies?.Count ?? 0) > 0;
        if (!hasTargets)
        {
            return $"'{name}' must have a target: practice drones ('drones': true, with drones in arena data) or 'enemies'.";
        }

        return StartsApart(arena, catalog) ? null : $"'{name}' must start its enemies apart: the circles around their hulls may not overlap.";
    }

    /// <summary>True when no two enemies start with the circles around their hulls overlapping.</summary>
    private bool StartsApart(ArenaLayout arena, EnemyCatalog catalog)
    {
        var enemies = Targets(arena, catalog).OfType<Enemy>().ToList();
        return !enemies.Where((enemy, index) => enemies.Skip(index + 1).Any(other => Touch(enemy, other))).Any();
    }

    private static bool Touch(Enemy one, Enemy other)
    {
        return (one.Position - other.Position).Length < one.Shape.Radius + other.Shape.Radius;
    }
}
