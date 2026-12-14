using System.Collections.Generic;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>The data a fight runs on: the ship, the arena, the weapons in the ship's slots, and the picked fight's targets at their start.</summary>
public sealed record FightData(ShipParameters Ship, ArenaLayout Arena, IReadOnlyList<WeaponParameters> Weapons, IReadOnlyList<ITarget> Targets)
{
    /// <summary>Reads hulls.json, arena.json, weapons.json, enemies.json and fights.json, arms the slots and sets up the fight; the first error wins.</summary>
    /// <param name="loadout">The hull and weapons picked on the loadout screen, or null for the first hull with its starting weapons.</param>
    /// <param name="fightId">The fight picked on the loadout screen, or null for the first in fights.json.</param>
    /// <param name="seed">Decides a random fight's enemies and starts; other fights leave it unused.</param>
    public static Result<FightData> Load(Loadout? loadout = null, string? fightId = null, int seed = 0)
    {
        var hulls = DataFiles.LoadHulls();
        var arena = DataFiles.LoadArena();
        var catalog = DataFiles.LoadWeapons();
        var enemies = DataFiles.LoadEnemies();
        if (hulls.Value is null || arena.Value is null || catalog.Value is null || enemies.Value is null)
        {
            return Result<FightData>.Fail(hulls.Error ?? arena.Error ?? catalog.Error ?? enemies.Error ?? "Fight data did not load.");
        }

        var fights = DataFiles.LoadFights(arena.Value, enemies.Value);
        if (fights.Value is null)
        {
            return Result<FightData>.Fail(fights.Error ?? "Fight data did not load.");
        }

        loadout ??= Loadout.Starting(hulls.Value.First);
        var ship = hulls.Value.Find(loadout.Hull);
        if (ship is null)
        {
            return Result<FightData>.Fail($"The loadout names the hull '{loadout.Hull}', which hull data does not have.");
        }

        var weapons = catalog.Value.Arm(ship, loadout.Slots);
        if (weapons.Value is null)
        {
            return Result<FightData>.Fail(weapons.Error ?? "The ship's slots could not be armed.");
        }

        var targets = fights.Value.Find(fightId).Targets(arena.Value, enemies.Value, seed);
        if (targets.Value is null)
        {
            return Result<FightData>.Fail(targets.Error ?? "The fight's targets could not be set up.");
        }

        return Result<FightData>.Ok(new FightData(ship, arena.Value, weapons.Value, targets.Value));
    }
}
