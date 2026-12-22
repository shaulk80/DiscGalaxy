namespace DiscGalaxy.Core;

/// <summary>One kind of enemy in a custom fight's lineup (<see cref="Lineup"/>).</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Count">How many of them the player picked, from 0.</param>
/// <param name="Most">At most how many of them may be picked.</param>
public sealed record LineupEntry(EnemyKind Kind, int Count, int Most);
