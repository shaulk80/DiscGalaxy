namespace DiscGalaxy.Core;

/// <summary>The ship after the rams of one step struck it (<see cref="Ramming.Strike"/>), and what each did, for the game to show.</summary>
public sealed record RamsResolved(Ship Ship, IReadOnlyList<ShipHit> Hits);
