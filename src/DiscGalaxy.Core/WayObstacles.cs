namespace DiscGalaxy.Core;

/// <summary>What an enemy steers around on its way to a goal (<see cref="EnemyPilot.Way"/>); all circles already include the enemy's own size.</summary>
/// <param name="Solid">What it would bump into: asteroids, a planet or a star's heat, the player's ship.</param>
/// <param name="Mines">The rooms of the ship's mines it avoids (<see cref="MineWatch"/>); none on the way of an attack.</param>
internal readonly record struct WayObstacles(IEnumerable<Circle> Solid, IEnumerable<Circle> Mines);
