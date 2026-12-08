using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>The hull a subject renders: its own candidate outline, or the outline in the data by its id.</summary>
public static class BakeHulls
{
    public static Result<BakeHull> Find(HullSubject subject)
    {
        if (subject.Hull is not null)
        {
            return Result<BakeHull>.Ok(new BakeHull(HullPoint.Outline(subject.Hull), subject.Mounts));
        }

        if (subject.Id == ArtSprites.ShipId)
        {
            var ship = DataFiles.LoadShip();
            return ship.Value is null ? Result<BakeHull>.Fail(ship.Error ?? "No ship data.") : Result<BakeHull>.Ok(new BakeHull(ship.Value.HullShape, ship.Value.Mounts));
        }

        var enemies = DataFiles.LoadEnemies();
        var kind = enemies.Value?.Find(subject.Id);
        return kind is null ? Result<BakeHull>.Fail(enemies.Error ?? $"No enemy '{subject.Id}' in the enemy data.") : Result<BakeHull>.Ok(new BakeHull(kind.HullShape, null));
    }

    public static Vector2[] Corners(Polygon hull)
    {
        return [.. hull.Corners.Select(corner => corner.ToGodot())];
    }
}
