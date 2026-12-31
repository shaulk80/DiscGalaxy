namespace DiscGalaxy.Core;

/// <summary>
/// Something in a fight that the player's weapons hit and must break to win: a practice drone (<see cref="Drone"/>)
/// or an enemy ship (<see cref="Enemy"/>). Rounds, beams, missile locks, blasts, bumps, pause marks and the fight's
/// end treat every target by these rules; how it moves and shoots is its own. A target's missile or mine
/// (<see cref="IHostileOrdnance"/>) is one too for the ship's weapons alone; it need not be broken to win.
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

    /// <summary>True while a cloak hides it (<see cref="CloakParameters"/>): no missile locks on it and the pause does not mark it, but shots, blasts, mines and bumps meet it as ever.</summary>
    bool IsCloaked => false;

    /// <summary>True while missiles that locked on it lose their lock: in a cloak it gets away in (<see cref="EvadeParameters"/>), or as it lands from a teleport (<see cref="TeleportPart"/>).</summary>
    bool ShakesLocks => false;

    /// <summary>How far its gun's signal before a shot has come, 0 to 1; 0 when it has no gun or the gun is idle.</summary>
    double WindUpFraction { get; }

    /// <summary>Damage of one shot of its gun, mortar, launcher or mine layer, or null when it has none (a plain drone, a raider), so its signal is not a wind-up.</summary>
    double? ShotDamage { get; }

    /// <summary>The id of the sound its signal makes, when its weapon names one (<see cref="IFiringCycle.WindUpSound"/>); null for the sound of its weight.</summary>
    string? WindUpSound => null;

    /// <summary>The id of the sound each of its shots makes, when its weapon names one (<see cref="IFiringCycle.Sound"/>); null for the sound of its kind and weight.</summary>
    string? ShotSound => null;

    /// <summary>Hull left, 0 to 1.</summary>
    double Condition { get; }

    ITarget Damaged(double damage);

    /// <summary>It as the source of the damage its attack does to the ship (<see cref="DamageTaken"/>).</summary>
    DamageSource Source(ShipAttack attack);

    /// <summary>Where a shot's path first meets its hull or its shield, or null when it misses.</summary>
    TargetContact? Meets(Segment path);

    /// <summary>The point of its hull nearest to the given point, the point itself when it is inside: what a blast reaches.</summary>
    Vec2 NearestPoint(Vec2 point);

    /// <summary>True when its shield covers the hull point nearest the given point, so a blast centered there does no damage.</summary>
    bool Guards(Vec2 point);

    /// <summary>Where the ship's hull overlaps it: the push that moves the ship out, or null.</summary>
    /// <param name="hull">The ship's hull outline in ship coordinates (<see cref="ShipParameters.HullShape"/>).</param>
    HullContact? Contact(ShipState ship, Polygon hull);

    /// <summary>Where it overlaps a loose piece of debris: the push that moves it out, or null; a missile or a mine passes them (<see cref="LooseDebris"/>).</summary>
    HullContact? Contact(Circle piece)
    {
        return null;
    }

    /// <summary>
    /// Its strike at the ship, if it strikes now (a rushing raider's discharge, <see cref="Striking"/>): itself after
    /// the strike and the hit. A target that does not strike stays as it is, with no hit.
    /// </summary>
    /// <param name="around">The ship and the targets after the bumps, the arena and the time.</param>
    /// <param name="hull">The ship's hull outline in ship coordinates (<see cref="ShipParameters.HullShape"/>).</param>
    TargetStrike Strike(Surroundings around, Polygon hull)
    {
        return new TargetStrike(this, null);
    }

    /// <summary>Moved by the shift, with the velocity change added; a bump from the ship (<see cref="TargetCollisions.Bump"/>) or from loose debris (<see cref="LooseDebris"/>).</summary>
    ITarget Knocked(Vec2 shift, Vec2 velocityChange);

    /// <summary>One step of its own motion, before the bumps; a broken target stays where it is.</summary>
    /// <param name="around">The player's ship after its own step, the other targets, the arena and the time.</param>
    ITarget Moved(Surroundings around, double deltaSeconds);

    /// <summary>The same step with its impact on the planet, if the planet hurt it; a drone keeps to its lane and is never hurt.</summary>
    TargetFlight Flown(Surroundings around, double deltaSeconds)
    {
        return new TargetFlight(Moved(around, deltaSeconds));
    }

    /// <summary>One step of its gun, mortar, launcher or mine layer; a target without any, or a broken one, does not fire.</summary>
    /// <param name="ship">The player's ship after its step, its weapons and the bumps.</param>
    TargetShot Aimed(ShipState ship, double deltaSeconds);
}
