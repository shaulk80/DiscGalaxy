using Godot;

namespace DiscGalaxy.Game;

/// <summary>Where a shield is drawn, for a ripple on it: the player's ring or an enemy's front arc.</summary>
/// <param name="Heading">Radians the owner points along; a ripple's angle counts from it.</param>
/// <param name="HalfAngle">Radians the shield covers to each side of the heading; pi for a whole ring.</param>
/// <param name="Hostile">True for an enemy's shield, which ripples in its own color.</param>
public readonly record struct ShieldRing(Vector2 Center, float Radius, float Heading, float HalfAngle, bool Hostile);
