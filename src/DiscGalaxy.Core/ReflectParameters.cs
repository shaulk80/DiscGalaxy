using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The values of Reflect, the fast hull's signature system (decision 0035): F raises a reflecting shield at the
/// shield's ring for as long as the system runs; a hostile round that meets it flies back at the target that fired it
/// (<see cref="Bounced"/>) and the ship takes nothing from it. The "reflect" object of a hull's "signature" in
/// game/data/hulls.json.
/// </summary>
/// <param name="DamageFactor">The reflected round's damage is the round's own times this.</param>
/// <param name="SpeedFactor">The reflected round's speed is the round's own times this.</param>
/// <param name="RoundSeconds">How long a reflected round flies before it is gone, if it meets nothing.</param>
public sealed record ReflectParameters(
    [property: JsonPropertyName("damageFactor"), JsonRequired] double DamageFactor,
    [property: JsonPropertyName("speedFactor"), JsonRequired] double SpeedFactor,
    [property: JsonPropertyName("roundSeconds"), JsonRequired] double RoundSeconds)
{
    /// <summary>
    /// The hostile round turned into the ship's own, leaving the point where it met the ring: aimed where its shooter
    /// will be when it gets there (the shooter's velocity times the flight time to it, once), or straight back the way
    /// it came when its shooter is unknown or broken. It keeps its shooter, whose shield lets it through
    /// (<see cref="RoundFlight"/>), and loses its source: it no longer hurts the ship.
    /// </summary>
    /// <param name="shooter">The target that fired it, as it is now; null when unknown.</param>
    public Round Bounced(Round round, Vec2 point, ITarget? shooter)
    {
        var speed = round.Velocity.Length * SpeedFactor;
        var direction = Direction(round, point, shooter, speed);
        return new Round(point, direction * speed, RoundSeconds, round.Damage * DamageFactor, null, round.Shooter);
    }

    /// <param name="name">How error messages name this object, such as "signature.reflect".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.damageFactor", DamageFactor)
            ?? DataChecks.Positive($"{name}.speedFactor", SpeedFactor)
            ?? DataChecks.Positive($"{name}.roundSeconds", RoundSeconds);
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
