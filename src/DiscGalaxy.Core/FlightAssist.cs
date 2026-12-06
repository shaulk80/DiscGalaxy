namespace DiscGalaxy.Core;

/// <summary>
/// What the aether does to the ship while flight assist is on (Ctrl not held): the drag of every mode, plus the
/// side grip or the steering of <see cref="FlightAssistMode"/>. Grip and steering pause while the pilot strafes,
/// so sideways movement on purpose is never cancelled.
/// </summary>
public static class FlightAssist
{
    public static Vec2 Apply(Vec2 velocity, double heading, bool strafing, FlightParameters parameters, double deltaSeconds)
    {
        var held = strafing ? velocity : Hold(velocity, heading, parameters, deltaSeconds);
        return held * Math.Exp(-parameters.AssistDrag * deltaSeconds);
    }

    private static Vec2 Hold(Vec2 velocity, double heading, FlightParameters parameters, double deltaSeconds)
    {
        return parameters.AssistMode switch
        {
            FlightAssistMode.SideGrip => Grip(velocity, heading, parameters.AssistGrip * deltaSeconds),
            FlightAssistMode.Steering => Steer(velocity, heading, parameters.AssistSteerRate * deltaSeconds),
            _ => velocity,
        };
    }

    /// <summary>Lets the sideways part of the velocity fade exponentially; the forward part stays.</summary>
    private static Vec2 Grip(Vec2 velocity, double heading, double gripStep)
    {
        var forward = Vec2.FromAngle(heading);
        var right = Vec2.FromAngle(heading + (Math.PI / 2));
        var side = velocity.Dot(right) * Math.Exp(-gripStep);
        return (forward * velocity.Dot(forward)) + (right * side);
    }

    /// <summary>Turns the velocity toward the heading by at most the given angle, keeping the speed.</summary>
    private static Vec2 Steer(Vec2 velocity, double heading, double maxAngle)
    {
        var speed = velocity.Length;
        if (speed == 0)
        {
            return velocity;
        }

        var direction = velocity.Angle;
        var gap = WrapAngle(heading - direction);
        return Vec2.FromAngle(direction + Math.Clamp(gap, -maxAngle, maxAngle)) * speed;
    }

    /// <summary>The same angle in the range -pi to pi, so the velocity turns the short way round.</summary>
    private static double WrapAngle(double radians)
    {
        return Math.IEEERemainder(radians, 2 * Math.PI);
    }
}
