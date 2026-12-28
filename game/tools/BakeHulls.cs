using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// The hull a subject renders: its own candidate outline, or the outline in the data by its id: a player hull (an id
/// in hulls.json, with a gun pod per slot), a practice drone or turret (round, the radius of the first such drone in
/// asteroid-field.json), a kind of debris (an id in debris.json), or an enemy.
/// </summary>
public static class BakeHulls
{
    public static Result<BakeHull> Find(HullSubject subject)
    {
        if (subject.Hull is not null)
        {
            return Result<BakeHull>.Ok(new BakeHull(HullPoint.Outline(subject.Hull), subject.Mounts, subject.Pods ?? []));
        }

        var hulls = DataFiles.LoadHulls();
        if (hulls.Value is null)
        {
            return Result<BakeHull>.Fail(hulls.Error ?? "No hull data.");
        }

        if (hulls.Value.Find(subject.Id) is { } ship)
        {
            return Result<BakeHull>.Ok(PlayerHull(ship));
        }

        if (subject.Id is ArtSprites.DroneId or ArtSprites.TurretId)
        {
            return DroneHull(subject.Id == ArtSprites.TurretId);
        }

        if (DataFiles.LoadDebris().Value?.Find(subject.Id) is { } debris)
        {
            return Result<BakeHull>.Ok(new BakeHull(debris.Shape, null, []));
        }

        var enemies = DataFiles.LoadEnemies();
        var kind = enemies.Value?.Find(subject.Id);
        return kind is null ? Result<BakeHull>.Fail(enemies.Error ?? $"No hull, debris or enemy '{subject.Id}' in the data.") : Result<BakeHull>.Ok(new BakeHull(kind.HullShape, null, []));
    }

    private static BakeHull PlayerHull(ShipParameters ship)
    {
        return new BakeHull(ship.HullShape, ship.Mounts, [.. ship.Slots.Select(slot => slot.Pod)]);
    }

    /// <summary>The round hull of the first drone in the arena data that has a gun (a turret) or has none.</summary>
    private static Result<BakeHull> DroneHull(bool armed)
    {
        var arena = DataFiles.LoadArena();
        var drone = arena.Value?.Drones.FirstOrDefault(placement => (placement.Gun is not null) == armed);
        return drone is null
            ? Result<BakeHull>.Fail(arena.Error ?? $"No {(armed ? "turret" : "drone")} in the arena data.")
            : Result<BakeHull>.Ok(new BakeHull(Polygon.Round(drone.Radius, ArtSprites.DroneCorners), null, []));
    }

    public static Vector2[] Corners(Polygon hull)
    {
        return [.. hull.Corners.Select(corner => corner.ToGodot())];
    }
}
