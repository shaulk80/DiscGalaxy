using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A target or the player's ship breaking up: its hull's pieces (<see cref="ShardLayout"/>) fly apart from where it
/// broke, drifting on with the speed it had, while the mark ages. Only drawing; the break itself is a Core rule.
/// </summary>
/// <param name="Mark">Where it broke, how far its farthest corner reached, and its age.</param>
/// <param name="SpriteId">The sprite its pieces are cut from (<see cref="ArtSprites"/>).</param>
/// <param name="Heading">Radians the hull pointed when it broke.</param>
/// <param name="Velocity">Pixels per second it moved when it broke.</param>
/// <param name="Ship">True for the player's ship.</param>
/// <param name="Shards">Its pieces, in the hull's frame at its size in the arena.</param>
public sealed record Wreck(FadingMark Mark, string SpriteId, float Heading, Vector2 Velocity, bool Ship, IReadOnlyList<Shard> Shards)
{
    /// <summary>A target as it broke: an enemy by its kind's hull, a drone or turret by its round hull.</summary>
    public static Wreck Of(ITarget target, double duration)
    {
        var position = target.Position.ToGodot();
        var mark = new FadingMark(position, (float)target.Shape.Radius, 0, duration);
        if (target is Enemy enemy)
        {
            return Broken(mark, enemy.Kind.Id, (float)enemy.Motion.Heading, target.Velocity.ToGodot(), false, enemy.Kind.HullShape);
        }

        var id = target is Drone { Placement.Gun: not null } ? ArtSprites.TurretId : ArtSprites.DroneId;
        return Broken(mark, id, 0, target.Velocity.ToGodot(), false, Polygon.Round(target.Shape.Radius, ArtSprites.DroneCorners));
    }

    /// <param name="hull">The ship's hull outline from the ship data (<see cref="ShipParameters.HullShape"/>).</param>
    public static Wreck Of(Ship ship, Polygon hull, double duration)
    {
        var mark = new FadingMark(ship.Motion.Position.ToGodot(), (float)hull.Reach, 0, duration);
        return Broken(mark, ArtSprites.ShipId, (float)ship.Motion.Heading, ship.Motion.Velocity.ToGodot(), true, hull);
    }

    private static Wreck Broken(FadingMark mark, string spriteId, float heading, Vector2 velocity, bool ship, Polygon hull)
    {
        // The break's place picks the pieces, so each wreck breaks its own way.
        var seed = SplitMix.Mix(((ulong)Mathf.RoundToInt(mark.Position.X) << 32) ^ (uint)Mathf.RoundToInt(mark.Position.Y));
        var shards = ShardLayout.For([.. hull.Corners.Select(corner => corner.ToGodot())], seed);
        return new Wreck(mark, spriteId, heading, velocity, ship, shards);
    }
}
