namespace DiscGalaxy.Core;

/// <summary>Where a missile or a shell got to in one step (<see cref="WarheadFlight.Advance"/>).</summary>
/// <param name="Explodes">It explodes there: it touched something, or its time ran out.</param>
public readonly record struct WarheadMove(Vec2 Position, bool Explodes);
