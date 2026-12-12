namespace DiscGalaxy.Core;

/// <summary>One line of the targets a fight brings, as the session screen previews them: what they are and how many.</summary>
/// <param name="Ship">A practice drone, a practice turret or an enemy.</param>
/// <param name="Count">How many of them the fight brings, at least one.</param>
/// <param name="Kind">The enemy's kind for <see cref="RosterShip.Enemy"/>; null for drones and turrets.</param>
public sealed record RosterLine(RosterShip Ship, int Count, EnemyKind? Kind = null);
