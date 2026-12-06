namespace DiscGalaxy.Core;

/// <summary>
/// How an enemy kind flies and when its gun may wind up (<see cref="EnemyKind.Behavior"/>): attack passes in a swarm
/// (<see cref="PassBehavior"/>) or holding off at a middle distance (<see cref="StandoffBehavior"/>). Each step the
/// enemy first moves its behavior's state on, then flies with the input the behavior gives, the same
/// <see cref="ShipInput"/> the keyboard gives the player.
/// </summary>
public interface IEnemyBehavior
{
    /// <summary>The enemy with its behavior's state moved on by one step, before it flies.</summary>
    Enemy Advanced(Enemy enemy, Surroundings around, double deltaSeconds);

    /// <summary>The flight input of one step.</summary>
    ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds);

    /// <summary>True when its gun may start a wind-up at the ship.</summary>
    bool MayFire(Enemy enemy, ShipState ship);
}
