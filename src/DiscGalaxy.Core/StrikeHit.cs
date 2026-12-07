namespace DiscGalaxy.Core;

/// <summary>A target's strike that reached the player's ship (<see cref="ITarget.Strike"/>, a raider's discharge).</summary>
/// <param name="Source">Where the strike came from: the striker's center.</param>
/// <param name="Position">The point of the ship's hull nearest the source, the source itself when it is inside.</param>
/// <param name="Damage">The strike's damage.</param>
public readonly record struct StrikeHit(Vec2 Source, Vec2 Position, double Damage);
