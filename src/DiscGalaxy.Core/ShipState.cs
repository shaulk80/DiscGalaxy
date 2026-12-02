namespace DiscGalaxy.Core;

/// <summary>Position, velocity and heading of a ship. Heading 0 points along +X, positive turns clockwise on screen (Y down).</summary>
public readonly record struct ShipState(Vec2 Position, Vec2 Velocity, double Heading);
