namespace DiscGalaxy.Core;

/// <summary>A circle in world units: the shape the collision rules give to asteroids, debris (fixed and loose) and practice drones.</summary>
public readonly record struct Circle(Vec2 Center, double Radius)
{
    /// <summary>The point of the circle nearest to the given point, the point itself when it is inside.</summary>
    public Vec2 NearestPoint(Vec2 point)
    {
        var offset = point - Center;
        var distance = offset.Length;
        return distance > Radius ? Center + (offset * (Radius / distance)) : point;
    }
}
