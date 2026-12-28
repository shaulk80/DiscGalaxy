using System.Collections.Generic;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>The data a fight runs on: the ship, the arena, the weapons in the ship's slots, and the picked fight's targets at their start.</summary>
public sealed record FightData(ShipParameters Ship, ArenaLayout Arena, IReadOnlyList<WeaponParameters> Weapons, IReadOnlyList<ITarget> Targets)
{
    /// <summary>Reads hulls.json, the arena files, weapons.json, the enemy files and fights.json, arms the slots and sets up the fight with the enemies at the difficulty level; the first error wins.</summary>
    /// <param name="loadout">The hull and weapons picked on the loadout screen, or null for the first hull with its starting weapons.</param>
    /// <param name="fightId">The fight picked on the loadout screen, or null for the first in fights.json.</param>
    /// <param name="seed">Decides a random fight's enemies and starts, and the custom fight's starts; other fights leave it unused.</param>
    /// <param name="difficulty">The level picked on the loadout screen.</param>
    /// <param name="lineup">The custom fight's enemies picked on the loadout screen, or null for those it starts a session with.</param>
    /// <param name="arenaId">The arena picked on the loadout screen, or null for the first of the arena files.</param>
    public static Result<FightData> Load(Loadout? loadout = null, string? fightId = null, int seed = 0, Difficulty difficulty = Difficulty.Easy, Lineup? lineup = null, string? arenaId = null)
    {
        var hulls = DataFiles.LoadHulls();
        var arenas = DataFiles.LoadArenas();
        var catalog = DataFiles.LoadWeapons();
        var enemies = DataFiles.LoadEnemies();
        if (hulls.Value is null || arenas.Value is null || catalog.Value is null || enemies.Value is null)
        {
            return Result<FightData>.Fail(hulls.Error ?? arenas.Error ?? catalog.Error ?? enemies.Error ?? "Fight data did not load.");
        }

        var arena = arenaId is null ? arenas.Value.First : arenas.Value.Find(arenaId);
        if (arena is null)
        {
            return Result<FightData>.Fail($"No arena file has the id '{arenaId}'.");
        }

        var fights = DataFiles.LoadFights(new ArenaCatalog([arena]), enemies.Value);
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

        var leveled = enemies.Value.At(difficulty);
        if (leveled.Value is null)
        {
            return Result<FightData>.Fail(leveled.Error ?? "The enemies could not be set to the difficulty level.");
        }

        var targets = fights.Value.Find(fightId).Targets(arena, leveled.Value, seed, lineup);
        if (targets.Value is null)
        {
            return Result<FightData>.Fail(targets.Error ?? "The fight's targets could not be set up.");
        }

        return Result<FightData>.Ok(new FightData(ship, arena, weapons.Value, targets.Value));
    }
}
