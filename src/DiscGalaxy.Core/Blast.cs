namespace DiscGalaxy.Core;

/// <summary>A missile (the ship's or a hostile one), a shell (the ship's or a hostile mortar's) or a mine (the ship's or a hostile one) that exploded in the last step, for the game to show.</summary>
/// <param name="Radius">The weapon's blast radius.</param>
public readonly record struct Blast(Vec2 Center, double Radius);
