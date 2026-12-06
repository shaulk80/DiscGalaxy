namespace DiscGalaxy.Core;

/// <summary>
/// Where the player's hull overlaps an enemy's hull, both outlines placed in the world (<see cref="TargetCollisions"/>).
/// The corner pressed deepest into the other outline decides: a ship corner inside the enemy is pushed out to the
/// enemy's nearest edge, and an enemy corner inside the ship pushes the ship's nearest edge past it. Two outlines
/// that cross without a corner inside the other (two thin spikes) count as apart; at the game's speeds a corner is
/// inside first.
/// </summary>
public static class HullOverlap
{
    /// <summary>The push that moves the ship out of the overlap and the normal along it, or null when they do not overlap.</summary>
    public static HullContact? Between(Polygon ship, Polygon other)
    {
        var pushes = ship.Corners.Where(other.Contains).Select(corner => other.NearestPoint(corner) - corner)
            .Concat(other.Corners.Where(ship.Contains).Select(corner => corner - ship.NearestPoint(corner)));
        var push = pushes.DefaultIfEmpty(Vec2.Zero).MaxBy(candidate => candidate.Length);
        var depth = push.Length;
        return depth > 0 ? new HullContact(push, push * (1 / depth)) : null;
    }
}
