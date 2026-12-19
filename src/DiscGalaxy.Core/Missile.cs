namespace DiscGalaxy.Core;

/// <summary>
/// A blast missile in flight: it flies at its weapon's speed along its heading, turning toward the target it locked
/// at launch, until it touches something or its time runs out (<see cref="MissileFlight"/>).
/// </summary>
/// <param name="Heading">Direction of flight in radians, as <see cref="Vec2.Angle"/>.</param>
/// <param name="SecondsLeft">Time until it explodes on its own (<see cref="MissileParameters.FlightSeconds"/> at launch).</param>
/// <param name="Target">Index of the locked target in <see cref="Fight.Targets"/>; null when it has no lock or lost it.</param>
public readonly record struct Missile(Vec2 Position, double Heading, double SecondsLeft, int? Target, MissileParameters Weapon)
{
    public Vec2 Velocity => Vec2.FromAngle(Heading) * Weapon.Speed;

    /// <summary>Time since its launch.</summary>
    public double SecondsFlown => Weapon.FlightSeconds - SecondsLeft;

    /// <summary>
    /// Turned toward its target by at most the weapon's turn rate for the step. A missile whose target broke up
    /// loses its lock and flies straight on.
    /// </summary>
    public Missile Steered(IReadOnlyList<ITarget> targets, double deltaSeconds)
    {
        if (Target is not { } index || index >= targets.Count || targets[index].IsBroken)
        {
            return this with { Target = null };
        }

        var offset = targets[index].Position - Position;
        if (offset.Length == 0)
        {
            return this;
        }

        var turn = Math.IEEERemainder(offset.Angle - Heading, Math.Tau);
        var limit = Weapon.TurnRate * deltaSeconds;
        return this with { Heading = Math.IEEERemainder(Heading + Math.Clamp(turn, -limit, limit), Math.Tau) };
    }
}
