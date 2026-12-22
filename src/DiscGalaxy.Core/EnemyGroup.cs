namespace DiscGalaxy.Core;

/// <summary>Enemies of one kind that still need a start (<see cref="GroupPlacer"/>).</summary>
/// <param name="Enemy">The id of its kind in game/data/enemies.</param>
/// <param name="Count">How many of them, at least one.</param>
/// <param name="Spread">Pixels between neighbors in the group's row.</param>
internal sealed record EnemyGroup(string Enemy, int Count, double Spread);
