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

    /// <summary>The circle around it, for marks, locks and break-ups; a drone's shots, blasts and bumps meet it too.</summary>
    Circle Shape { get; }

    /// <summary>Its mass as a share of the ship's, for a bump; null for a practice drone's (<see cref="DroneKnockParameters.Mass"/>).</summary>
    double? Mass { get; }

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

    /// <summary>Where a shot's path first meets its hull or its shield, or null when it misses.</summary>
    TargetContact? Meets(Segment path);

    /// <summary>The point of its hull nearest to the given point, the point itself when it is inside: what a blast reaches.</summary>
    Vec2 NearestPoint(Vec2 point);

    /// <summary>True when its shield covers the side the point lies on, so a blast centered there does no damage.</summary>
    bool Guards(Vec2 point);

    /// <summary>Where the ship's hull overlaps it: the push that moves the ship out, or null.</summary>
    /// <param name="hull">The ship's hull outline in ship coordinates (<see cref="ShipParameters.HullShape"/>).</param>
    HullContact? Contact(ShipState ship, Polygon hull);

    /// <summary>Damage it does to the ship when it meets it now (a raider's ram, <see cref="TargetCollisions.Bump"/>); 0 for the others.</summary>
    double RamDamage => 0;

    /// <summary>After its ram met the ship; a target that does not ram stays as it is.</summary>
    ITarget Rammed()
    {
        return this;
    }

    /// <summary>Moved by the shift, with the velocity change added; a bump from the ship (<see cref="TargetCollisions.Bump"/>).</summary>
    ITarget Knocked(Vec2 shift, Vec2 velocityChange);

    /// <summary>One step of its own motion, before the bumps; a broken target stays where it is.</summary>
    /// <param name="around">The player's ship after its own step, the other targets, the arena and the time.</param>
    ITarget Moved(Surroundings around, double deltaSeconds);

    /// <summary>One step of its gun; a target without a gun, or a broken one, does not fire.</summary>
    /// <param name="ship">The player's ship after its step, its weapons and the bumps.</param>
    TargetShot Aimed(ShipState ship, double deltaSeconds);
}
