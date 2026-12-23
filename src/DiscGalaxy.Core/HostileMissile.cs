namespace DiscGalaxy.Core;

/// <summary>
/// A target's missile in flight (decision 0047): it homes on the player's ship at its launcher's speed and turn rate
/// (<see cref="HostileMissileFlight"/>), and the ship's weapons can shoot it down (<see cref="IHostileOrdnance"/>).
/// </summary>
/// <param name="Heading">Direction of flight in radians, as <see cref="Vec2.Angle"/>.</param>
/// <param name="SecondsLeft">Time until it explodes on its own.</param>
/// <param name="Hull">Hull points left; it is shot down when they are gone.</param>
/// <param name="Attacker">Whose launcher fired it, for the result screen.</param>
/// <param name="Shooter">The index in <see cref="Fight.Targets"/> of the target that launched it, where Reflect sends it back; null when unknown.</param>
public readonly record struct HostileMissile(Vec2 Position, double Heading, double SecondsLeft, double Hull, LauncherParameters Launcher, DamageSource Attacker, int? Shooter = null) : IHostileOrdnance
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

    /// <summary>Turned toward the ship by at most the launcher's turn rate for the step.</summary>
    public HostileMissile Steered(Vec2 ship, double deltaSeconds)
    {
        return this with { Heading = Homing.Turned(Position, Heading, ship, Launcher.TurnRate, deltaSeconds) };
    }

    public ITarget Damaged(double damage)
    {
        return this with { Hull = Math.Max(0, Hull - damage) };
    }

    DamageSource ITarget.Source(ShipAttack attack)
    {
        return Attacker;
    }
}
