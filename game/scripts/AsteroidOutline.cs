using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The lumpy look of an asteroid. Collisions use its circle (<see cref="Asteroid.Shape"/>); the outline only
/// wobbles a little around that circle, so contact looks right. The same seed gives the same outline every fight.
/// </summary>
public static class AsteroidOutline
{
    private const int Corners = 16;

    /// <summary>Corners lie between these shares of the radius.</summary>
    private const double Inner = 0.93;

    private const double Outer = 1.04;

    public static Vector2[] For(Asteroid asteroid, int seed)
    {
        var random = new Random(seed);
        var corners = new Vector2[Corners];
        for (var index = 0; index < Corners; index++)
        {
            var reach = asteroid.Radius * (Inner + (random.NextDouble() * (Outer - Inner)));
            var direction = Vec2.FromAngle(Math.Tau * index / Corners);
            corners[index] = new Vector2((float)(asteroid.X + (direction.X * reach)), (float)(asteroid.Y + (direction.Y * reach)));
        }

        return corners;
    }
}
