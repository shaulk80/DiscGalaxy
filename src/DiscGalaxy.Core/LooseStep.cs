namespace DiscGalaxy.Core;

/// <summary>The ship, the targets and the loose debris after they bumped into each other (<see cref="LooseDebris.Step"/>).</summary>
public sealed record LooseStep(ShipState Ship, IReadOnlyList<ITarget> Targets, IReadOnlyList<LoosePiece> Pieces);
