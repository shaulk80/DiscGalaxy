using Godot;

namespace DiscGalaxy.Game;

/// <summary>Where the player's shield ring is drawn, for a ripple on it.</summary>
/// <param name="Heading">Radians the ship points along; a ripple's angle counts from it.</param>
public readonly record struct ShieldRing(Vector2 Center, float Radius, float Heading);
