using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>Spike of M5: a hull outline from the data at hull size 1, by the id the subjects use.</summary>
public static class SpikeHulls
{
    public static Result<Polygon> Find(string id)
    {
        if (id == SpikeSprites.ShipId)
        {
            var ship = DataFiles.LoadShip();
            return ship.Value is null ? Result<Polygon>.Fail(ship.Error ?? "No ship data.") : Result<Polygon>.Ok(ship.Value.HullShape);
        }

        var enemies = DataFiles.LoadEnemies();
        var kind = enemies.Value?.Find(id);
        return kind is null ? Result<Polygon>.Fail(enemies.Error ?? $"No enemy '{id}' in the enemy data.") : Result<Polygon>.Ok(kind.HullShape);
    }

    public static Vector2[] Corners(Polygon hull)
    {
        return [.. hull.Corners.Select(corner => corner.ToGodot())];
    }
}
