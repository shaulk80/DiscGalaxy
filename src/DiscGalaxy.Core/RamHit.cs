namespace DiscGalaxy.Core;

/// <summary>A target's ram that met the player's ship in a bump (<see cref="TargetCollisions.Bump"/>).</summary>
/// <param name="Position">The point of the target's hull nearest the ship's center.</param>
/// <param name="Damage">The ram's damage (<see cref="ITarget.RamDamage"/>).</param>
public readonly record struct RamHit(Vec2 Position, double Damage);
