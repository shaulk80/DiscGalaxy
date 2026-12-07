namespace DiscGalaxy.Core;

/// <summary>
/// The ship and the targets after the strikes of one step (<see cref="Striking.Resolve"/>), what each strike did to
/// the ship, and which targets struck, for the game to show.
/// </summary>
/// <param name="Strikers">The indexes of the targets that struck, in <paramref name="Targets"/>.</param>
public sealed record StrikesResolved(Ship Ship, IReadOnlyList<ITarget> Targets, IReadOnlyList<ShipHit> Hits, IReadOnlyList<int> Strikers);
