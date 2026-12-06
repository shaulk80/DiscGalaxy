namespace DiscGalaxy.Core;

/// <summary>
/// Something in a fight that the player's weapons hit and must break to win: a practice drone (<see cref="Drone"/>)
/// or an enemy ship (<see cref="Enemy"/>). Rounds, beams, missile locks, blasts, bumps, pause marks and the fight's
/// end treat every target by these rules; how it moves and shoots is its own.
/// </summary>
public interface ITarget
{
    Vec2 Position { get; }

    /// <summary>Its velocity in the last step, for a bump.</summary>
    Vec2 Velocity { get; }

    /// <summary>The circle that shots, blasts and the ship's hull meet.</summary>
    Circle Shape { get; }

    /// <summary>Hull points left.</summary>
    double Hull { get; }

    /// <summary>Hull points at the start.</summary>
    double FullHull { get; }

    bool IsBroken { get; }

    /// <summary>How far its gun's signal before a shot has come, 0 to 1; 0 when it has no gun or the gun is idle.</summary>
    double WindUpFraction { get; }

    /// <summary>Hull left, 0 to 1.</summary>
    double Condition { get; }

    ITarget Damaged(double damage);

    /// <summary>Moved by the shift, with the velocity change added; a bump from the ship (<see cref="TargetCollisions.Bump"/>).</summary>
    ITarget Knocked(Vec2 shift, Vec2 velocityChange);

    /// <summary>One step of its own motion, before the bumps; a broken target stays where it is.</summary>
    /// <param name="ship">The player's ship after its own step.</param>
    /// <param name="seconds">Time since the fight started.</param>
    ITarget Moved(ShipState ship, ArenaLayout arena, double seconds, double deltaSeconds);

    /// <summary>One step of its gun; a target without a gun, or a broken one, does not fire.</summary>
    /// <param name="ship">The player's ship after its step, its weapons and the bumps.</param>
    TargetShot Aimed(ShipState ship, double deltaSeconds);
}
