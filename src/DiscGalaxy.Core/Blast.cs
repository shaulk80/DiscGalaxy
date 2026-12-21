namespace DiscGalaxy.Core;

/// <summary>A blast missile, a shell (the ship's or a hostile mortar's) or a mine that exploded in the last step, for the game to show.</summary>
/// <param name="Radius">The weapon's blast radius.</param>
public readonly record struct Blast(Vec2 Center, double Radius);
