using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The values of Reflect, the fast hull's signature system (decision 0035): F raises a reflecting shield at the
/// shield's ring for as long as the system runs; a hostile round or missile that meets it flies back at the target that
/// fired it (<see cref="Bounced(Round, Vec2, ITarget?)"/>) and the ship takes nothing from it. The "reflect" object of a hull's "signature" in
/// game/data/hulls.json.
/// </summary>
/// <param name="DamageFactor">The reflected round's damage is the round's own times this.</param>
/// <param name="SpeedFactor">The reflected round's speed is the round's own times this.</param>
/// <param name="RoundSeconds">How long a reflected round flies before it is gone, if it meets nothing.</param>
/// <param name="MissileTurnFactor">A reflected missile's turn rate is the missile's own times this, so it can follow the boat that launched it round a curve; left out, 1.</param>
public sealed record ReflectParameters(
    [property: JsonPropertyName("damageFactor"), JsonRequired] double DamageFactor,
    [property: JsonPropertyName("speedFactor"), JsonRequired] double SpeedFactor,
    [property: JsonPropertyName("roundSeconds"), JsonRequired] double RoundSeconds,
    [property: JsonPropertyName("missileTurnFactor")] double MissileTurnFactor = 1)
{
    /// <summary>
    /// The hostile round turned into the ship's own, leaving the point where it met the ring: aimed where its shooter
    /// will be when it gets there (the shooter's velocity times the flight time to it, once), or straight back the way
    /// it came when its shooter is unknown or broken. It keeps its shooter, whose shield lets it through
    /// (<see cref="RoundFlight"/>), and loses its source: it no longer hurts the ship. One a target's branch sent back
    /// (<see cref="Round.IsMirrored"/>) grows neither faster nor stronger.
    /// </summary>
    /// <param name="shooter">The target that fired it, as it is now; null when unknown.</param>
    public Round Bounced(Round round, Vec2 point, ITarget? shooter)
    {
        var speed = round.Velocity.Length * (round.IsMirrored ? 1 : SpeedFactor);
        var damage = round.Damage * (round.IsMirrored ? 1 : DamageFactor);
        var direction = Direction(round, point, shooter, speed);
        return round with { Position = point, Velocity = direction * speed, SecondsLeft = RoundSeconds, Damage = damage, Source = null };
    }

    /// <summary>
    /// The hostile missile turned into the ship's own (decision 0047), leaving the point where it met the ring: it starts
    /// toward its shooter, or straight back when that is unknown or broken, and homes on it, turning by
    /// <see cref="MissileTurnFactor"/>, and has its whole flight time again.
    /// </summary>
    /// <param name="shooter">The target that launched it, as it is now; null when unknown.</param>
    public Missile Bounced(HostileMissile missile, Vec2 point, ITarget? shooter)
    {
        var launcher = missile.Launcher;
        var speed = launcher.Speed * SpeedFactor;
        // Only the flight's values count here; the ship did not launch it, so it has no reload, price or lock.
        var weapon = new MissileParameters(0, 0, launcher.Damage * DamageFactor, launcher.BlastRadius, speed, launcher.TurnRate * MissileTurnFactor, speed * launcher.FlightSeconds, 0);
        var target = shooter is { IsBroken: false } ? missile.Shooter : null;
        var heading = target is null ? missile.Heading + Math.PI : (shooter!.Position - point).Angle;
        return new Missile(point, Math.IEEERemainder(heading, Math.Tau), weapon.FlightSeconds, target, weapon);
    }

    /// <param name="name">How error messages name this object, such as "signature.reflect".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.damageFactor", DamageFactor)
            ?? DataChecks.Positive($"{name}.speedFactor", SpeedFactor)
            ?? DataChecks.Positive($"{name}.roundSeconds", RoundSeconds)
            ?? DataChecks.Positive($"{name}.missileTurnFactor", MissileTurnFactor);
    }

    /// <summary>A unit vector toward where the shooter will be, or back along the round's path; zero for a round at rest.</summary>
    private static Vec2 Direction(Round round, Vec2 point, ITarget? shooter, double speed)
    {
        var aim = shooter is { IsBroken: false } && speed > 0 ? LeadPoint(shooter, point, speed) - point : round.Velocity * -1;
        var length = aim.Length;
        return length > 0 ? aim * (1 / length) : Vec2.Zero;
    }

    private static Vec2 LeadPoint(ITarget shooter, Vec2 point, double speed)
    {
        var flightSeconds = (shooter.Position - point).Length / speed;
        return shooter.Position + (shooter.Velocity * flightSeconds);
    }
}
