using System.Collections.Generic;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>The data a fight runs on: the ship, the arena, and the weapons in the ship's slots.</summary>
public sealed record FightData(ShipParameters Ship, ArenaLayout Arena, IReadOnlyList<WeaponParameters> Weapons)
{
    /// <summary>Reads ship.json, arena.json and weapons.json and arms the slots; the first error wins.</summary>
    /// <param name="loadout">The weapon ids picked on the loadout screen, or null for ship.json's slots.</param>
    public static Result<FightData> Load(Loadout? loadout = null)
    {
        var ship = DataFiles.LoadShip();
        var arena = DataFiles.LoadArena();
        var catalog = DataFiles.LoadWeapons();
        if (ship.Value is null || arena.Value is null || catalog.Value is null)
        {
            return Result<FightData>.Fail(ship.Error ?? arena.Error ?? catalog.Error ?? "Fight data did not load.");
        }

        var weapons = catalog.Value.Arm(loadout?.Slots ?? ship.Value.Slots);
        if (weapons.Value is null)
        {
            return Result<FightData>.Fail(weapons.Error ?? "The ship's slots could not be armed.");
        }

        return Result<FightData>.Ok(new FightData(ship.Value, arena.Value, weapons.Value));
    }
}
