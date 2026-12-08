using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>Spike of M5: the hull a subject renders: its own candidate outline, or the outline in the data by its id.</summary>
public static class SpikeHulls
{
    public static Result<SpikeHull> Find(HullSubject subject)
    {
        if (subject.Hull is not null)
        {
            return Result<SpikeHull>.Ok(new SpikeHull(HullPoint.Outline(subject.Hull), subject.Mounts));
        }

        if (subject.Id == SpikeSprites.ShipId)
        {
            var ship = DataFiles.LoadShip();
            return ship.Value is null ? Result<SpikeHull>.Fail(ship.Error ?? "No ship data.") : Result<SpikeHull>.Ok(new SpikeHull(ship.Value.HullShape, ship.Value.Mounts));
        }

        var enemies = DataFiles.LoadEnemies();
        var kind = enemies.Value?.Find(subject.Id);
        return kind is null ? Result<SpikeHull>.Fail(enemies.Error ?? $"No enemy '{subject.Id}' in the enemy data.") : Result<SpikeHull>.Ok(new SpikeHull(kind.HullShape, null));
    }

    public static Vector2[] Corners(Polygon hull)
    {
        return [.. hull.Corners.Select(corner => corner.ToGodot())];
    }
}
