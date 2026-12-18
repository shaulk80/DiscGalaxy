namespace DiscGalaxy.Core;

/// <summary>
/// A behavior part (decision 0041): how an enemy flies during one phase (<see cref="EnemyPhase"/>), when its gun may
/// wind up, and when the phase is over. Any enemy can use any part, with its own values from game/data/enemies.json;
/// what follows the phase is the phase's matter, not the part's.
/// </summary>
public interface IPhasePart
{
    /// <summary>How the phase stands, with the step already counted in the enemy's <see cref="Enemy.Phase"/>.</summary>
    PhaseOutcome Outcome(Enemy enemy, Surroundings around);

    /// <summary>The flight input of one step.</summary>
    ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds);

    /// <summary>True when the enemy's gun may start a wind-up at the ship.</summary>
    bool MayFire(Enemy enemy, ShipState ship);
}
