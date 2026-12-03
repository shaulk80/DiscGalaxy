namespace DiscGalaxy.Core;

/// <summary>A circle in world units: the shape the collision rules give to asteroids.</summary>
public readonly record struct Circle(Vec2 Center, double Radius);
