namespace DiscGalaxy.Core;

/// <summary>
/// Flight model: turn, thrust along the heading, strafe sideways, brake against the velocity, speed limit.
/// With flight assist on, the thin aether holds the ship (<see cref="FlightAssist"/>); drifting slips free of it,
/// so the ship keeps its momentum. Brake works in both modes, because it is the pilot's own engines.
/// </summary>
public static class ShipMotion
{
    public static ShipState Step(ShipState state, ShipInput input, ShipParameters parameters, double deltaSeconds)
    {
        var heading = state.Heading + (Math.Clamp(input.Turn, -1, 1) * parameters.TurnRate * deltaSeconds);
        var pushed = state.Velocity + (EnginePush(input, parameters, heading) * deltaSeconds);
        var braked = Brake(pushed, Math.Clamp(input.Brake, 0, 1) * parameters.BrakeDeceleration * deltaSeconds);
        var strafing = Math.Clamp(input.Strafe, -1, 1) != 0;
        var assisted = input.Drift ? braked : FlightAssist.Apply(braked, heading, strafing, parameters, deltaSeconds);
        var velocity = LimitSpeed(assisted, parameters.MaxSpeed);
        var position = state.Position + (velocity * deltaSeconds);

        return new ShipState(position, velocity, heading);
    }

    /// <summary>Acceleration from thrust (forward) and strafe (to the ship's right for positive input).</summary>
    private static Vec2 EnginePush(ShipInput input, ShipParameters parameters, double heading)
    {
        var forward = Vec2.FromAngle(heading);
        var right = Vec2.FromAngle(heading + (Math.PI / 2));
        var thrust = Math.Clamp(input.Thrust, 0, 1) * parameters.Acceleration;
        var strafe = Math.Clamp(input.Strafe, -1, 1) * parameters.StrafeAcceleration;
        return (forward * thrust) + (right * strafe);
    }

    /// <summary>Takes up to the given speed away along the velocity; the ship stops but never reverses.</summary>
    private static Vec2 Brake(Vec2 velocity, double speedLoss)
    {
        var speed = velocity.Length;
        if (speed <= speedLoss)
        {
            return Vec2.Zero;
        }

        return velocity * ((speed - speedLoss) / speed);
    }

    private static Vec2 LimitSpeed(Vec2 velocity, double maxSpeed)
    {
        var speed = velocity.Length;
        if (speed <= maxSpeed)
        {
            return velocity;
        }

        return velocity * (maxSpeed / speed);
    }
}
