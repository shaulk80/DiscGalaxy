namespace DiscGalaxy.Core;

/// <summary>The ship and the targets after they bumped into each other (<see cref="TargetCollisions.Bump"/>).</summary>
public sealed record TargetBump(ShipState Ship, IReadOnlyList<ITarget> Targets);
