namespace DiscGalaxy.Core;

/// <summary>Where a gun's round leaves (<see cref="GunState.Step"/>).</summary>
/// <param name="Direction">Unit vector the round flies along.</param>
/// <param name="Velocity">The shooter's velocity, which the round carries.</param>
public readonly record struct Muzzle(Vec2 Position, Vec2 Direction, Vec2 Velocity);
