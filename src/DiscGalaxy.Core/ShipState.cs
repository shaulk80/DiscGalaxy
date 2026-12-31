namespace DiscGalaxy.Core;

/// <summary>Position, velocity and heading of a ship. Heading 0 points along +X, positive turns clockwise on screen (Y down).</summary>
public readonly record struct ShipState(Vec2 Position, Vec2 Velocity, double Heading)
{
    /// <summary>
    /// The part of the velocity that gravity gave the ship and not its engines. Flight assist does not grip it to the nose,
    /// so a ship left alone falls straight down (<see cref="ShipMotion"/>).
    /// </summary>
    public Vec2 Fall { get; init; }

    /// <summary>How far a dive has raised the ship's speed limit; it fades slowly, so the speed of a slingshot lasts for a while.</summary>
    public double Boost { get; init; }
}
