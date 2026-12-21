namespace DiscGalaxy.Core;

/// <summary>
/// A target's missile in flight (decision 0047): it homes on the player's ship at its launcher's speed and turn rate
/// (<see cref="HostileMissileFlight"/>). To the ship's rounds, beams, blasts and mines it is one more target, a small
/// circle with a few hull points, so they shoot it down by the rules every target follows (<see cref="MissileScreen"/>).
/// It is not among the fight's targets: no missile locks on it and the fight is won without it. What only those do
/// (moving itself, firing, bumping the ship) it answers with nothing.
/// </summary>
/// <param name="Heading">Direction of flight in radians, as <see cref="Vec2.Angle"/>.</param>
/// <param name="SecondsLeft">Time until it explodes on its own.</param>
/// <param name="Hull">Hull points left; it is shot down when they are gone.</param>
/// <param name="Attacker">Whose launcher fired it, for the result screen.</param>
/// <param name="Shooter">The index in <see cref="Fight.Targets"/> of the target that launched it, where Reflect sends it back; null when unknown.</param>
public readonly record struct HostileMissile(Vec2 Position, double Heading, double SecondsLeft, double Hull, LauncherParameters Launcher, DamageSource Attacker, int? Shooter = null) : ITarget
{
    /// <summary>A fresh missile that leaves the point in the direction.</summary>
    public static HostileMissile Launched(Vec2 from, Vec2 direction, LauncherParameters launcher, DamageSource attacker)
    {
        return new HostileMissile(from, direction.Angle, launcher.FlightSeconds, launcher.MissileHull, launcher, attacker);
    }

    public Vec2 Velocity => Vec2.FromAngle(Heading) * Launcher.Speed;

    public Circle Shape => new(Position, Launcher.MissileRadius);

    public double FullHull => Launcher.MissileHull;

    public bool IsBroken => Hull <= 0;

    public double Condition => Math.Max(0, Hull) / FullHull;

    double? ITarget.Mass => null;

    double ITarget.WindUpFraction => 0;

    double? ITarget.ShotDamage => null;

    /// <summary>Turned toward the ship by at most the launcher's turn rate for the step.</summary>
    public HostileMissile Steered(Vec2 ship, double deltaSeconds)
    {
        return this with { Heading = Homing.Turned(Position, Heading, ship, Launcher.TurnRate, deltaSeconds) };
    }

    public ITarget Damaged(double damage)
    {
        return this with { Hull = Math.Max(0, Hull - damage) };
    }

    public TargetContact? Meets(Segment path)
    {
        return path.EntersAt(Shape) is { } fraction ? new TargetContact(fraction, false) : null;
    }

    public Vec2 NearestPoint(Vec2 point)
    {
        var offset = point - Position;
        var distance = offset.Length;
        return distance <= Launcher.MissileRadius ? point : Position + (offset * (Launcher.MissileRadius / distance));
    }

    DamageSource ITarget.Source(ShipAttack attack)
    {
        return Attacker;
    }

    bool ITarget.Guards(Vec2 point)
    {
        return false;
    }

    HullContact? ITarget.Contact(ShipState ship, Polygon hull)
    {
        return null;
    }

    ITarget ITarget.Knocked(Vec2 shift, Vec2 velocityChange)
    {
        return this;
    }

    ITarget ITarget.Moved(Surroundings around, double deltaSeconds)
    {
        return this;
    }

    TargetShot ITarget.Aimed(ShipState ship, double deltaSeconds)
    {
        return new TargetShot(this, null);
    }
}
