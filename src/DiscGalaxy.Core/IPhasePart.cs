namespace DiscGalaxy.Core;

/// <summary>
/// A behavior part (decision 0041): how an enemy flies during one phase (<see cref="EnemyPhase"/>), when its gun may
/// wind up, and when the phase is over. Any enemy can use any part, with its own values from game/data/enemies;
/// what follows the phase is the phase's matter, not the part's.
/// </summary>
public interface IPhasePart
{
    /// <summary>The direction from the player's ship the phase is about (<see cref="PhaseState.Bearing"/>), worked out once, as it begins; 0 for a part that needs none.</summary>
    double Bearing(Enemy enemy, Surroundings around)
    {
        return 0;
    }

    /// <summary>The enemy's phase state with the step counted in it, before the part is asked how the phase stands.</summary>
    PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds };
    }

    /// <summary>How the phase stands, with the step already counted in the enemy's <see cref="Enemy.Phase"/>.</summary>
    PhaseOutcome Outcome(Enemy enemy, Surroundings around);

    /// <summary>The enemy's motion at the start of its flight, with the burst of a dash in it; the same for a part that does not dash.</summary>
    ShipState Kicked(Enemy enemy, Surroundings around)
    {
        return enemy.Motion;
    }

    /// <summary>The enemy's motion as the phase ends in success, before the next phase begins; the same for a part that does not move it by itself.</summary>
    ShipState Leaving(Enemy enemy, Surroundings around)
    {
        return enemy.Motion;
    }

    /// <summary>The flight input of one step.</summary>
    ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds);

    /// <summary>True when the enemy's gun may start a wind-up at the ship.</summary>
    bool MayFire(Enemy enemy, ShipState ship);

    /// <summary>True when an enemy with a cloak that has recovered may put it on now (<see cref="CloakParameters"/>); it never does while it warns of an attack, whatever the part says.</summary>
    bool MayCloak(Enemy enemy, Surroundings around)
    {
        return true;
    }

    /// <summary>How bright the nose glows to warn of an attack other than the gun's, 0 to 1; 0 for a part without one.</summary>
    double Glow(PhaseState phase)
    {
        return 0;
    }

    /// <summary>The range check of its values: an error message, or null when they are usable.</summary>
    /// <param name="name">How error messages name this part, such as "phases[0].standoff".</param>
    string? Error(string name);
}
