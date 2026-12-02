namespace DiscGalaxy.Core;

/// <summary>Placeholder flight model for the walking skeleton: thrust along the heading, turn, damping, speed limit.</summary>
public static class ShipMotion
{
    public static ShipState Step(ShipState state, ShipInput input, ShipParameters parameters, double deltaSeconds)
    {
        var thrust = Math.Clamp(input.Thrust, 0, 1);
        var turn = Math.Clamp(input.Turn, -1, 1);

        var heading = state.Heading + (turn * parameters.TurnRate * deltaSeconds);
        var accelerated = state.Velocity + (Vec2.FromAngle(heading) * (thrust * parameters.Acceleration * deltaSeconds));
        var damped = accelerated * Math.Max(0, 1 - (parameters.Damping * deltaSeconds));
        var velocity = LimitSpeed(damped, parameters.MaxSpeed);
        var position = state.Position + (velocity * deltaSeconds);

        return new ShipState(position, velocity, heading);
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
