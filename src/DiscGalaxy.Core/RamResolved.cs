namespace DiscGalaxy.Core;

/// <summary>The ship and the targets after the ram of one step (<see cref="Ramming.Resolve"/>), and what the ram hit.</summary>
/// <param name="Ship">The ship; its Ram stopped when it hit something.</param>
public sealed record RamResolved(Ship Ship, IReadOnlyList<ITarget> Targets, IReadOnlyList<BodyHit> Hits);
