namespace DiscGalaxy.Core;

/// <summary>
/// Flight model: turn, thrust along the heading, strafe sideways, brake against the velocity, speed limit.
/// With flight assist on, the thin aether holds the ship (<see cref="FlightAssist"/>); drifting slips free of it,
/// so the ship keeps its momentum. Brake works in both modes, because it is the pilot's own engines.
/// The afterburner pushes harder along the nose and raises the speed limit; whether it burns is decided by
/// <see cref="Ship.Step"/>, which pays for it. Enemies fly by the same rules with their own values and no afterburner. The dash (<see cref="Dash"/>) gives a sideways or forward <see cref="Kick"/>;
/// while its burst runs, side grip pauses as it does while strafing, and the ship keeps the speed it has; Ram's
/// <see cref="Lunge"/> flies it at the mouse point on the same terms.
/// </summary>
public static class ShipMotion
{
    /// <param name="afterburning">The afterburner burns; it does nothing for a ship without one (<see cref="FlightParameters.Afterburner"/>).</param>
    /// <param name="dashing">A dash burst runs (<see cref="Dash.Active"/>).</param>
    public static ShipState Step(ShipState state, ShipInput input, bool afterburning, FlightParameters parameters, double deltaSeconds, bool dashing = false)
    {
        afterburning = afterburning && parameters.Afterburner is not null;
        var heading = state.Heading + (Math.Clamp(input.Turn, -1, 1) * parameters.TurnRate * deltaSeconds);
        var pushed = state.Velocity + (EnginePush(input, afterburning, parameters, heading) * deltaSeconds);
        var braked = Brake(pushed, Math.Clamp(input.Brake, 0, 1) * parameters.BrakeDeceleration * deltaSeconds);
        var strafing = Math.Clamp(input.Strafe, -1, 1) != 0 || dashing;
        var assisted = input.Drift ? braked : FlightAssist.Apply(braked, heading, strafing, parameters, deltaSeconds);
        var velocity = LimitSpeed(assisted, SpeedCap(state, afterburning, dashing, parameters, deltaSeconds));
        var position = state.Position + (velocity * deltaSeconds);

        return new ShipState(position, velocity, heading);
    }

    /// <summary>
    /// The dash's push: the part of the velocity along the dash direction (left, right or along the nose) becomes
    /// <paramref name="speed"/>, unless it is already faster that way; the part across it stays.
    /// <see cref="DashDirection.None"/> changes nothing.
    /// </summary>
    public static ShipState Kick(ShipState state, DashDirection direction, double speed)
    {
        if (direction == DashDirection.None)
        {
            return state;
        }

        var axis = Vec2.FromAngle(state.Heading + AngleFromNose(direction));
        var along = state.Velocity.Dot(axis);
        var velocity = state.Velocity + (axis * (Math.Max(speed, along) - along));
        return state with { Velocity = velocity };
    }

    /// <summary>
    /// Ram's lunge (decision 0034): the ship flies straight at the point at <paramref name="speed"/>, or faster when it
    /// already moves faster that way; whatever it had across that line is gone, so it goes where it was sent. A point
    /// on the ship's center sends it along the nose.
    /// </summary>
    public static ShipState Lunge(ShipState state, Vec2 toward, double speed)
    {
        var offset = toward - state.Position;
        var axis = offset.Length > 0 ? offset * (1 / offset.Length) : Vec2.FromAngle(state.Heading);
        var along = state.Velocity.Dot(axis);
        return state with { Velocity = axis * Math.Max(speed, along) };
    }

    /// <summary>Radians from the nose to the dash direction; positive turns clockwise on screen, toward the right.</summary>
    private static double AngleFromNose(DashDirection direction)
    {
        return direction switch
        {
            DashDirection.Left => -Math.PI / 2,
            DashDirection.Right => Math.PI / 2,
            _ => 0,
        };
    }

    /// <summary>Acceleration from thrust or afterburner (forward) and strafe (to the ship's right for positive input).</summary>
    private static Vec2 EnginePush(ShipInput input, bool afterburning, FlightParameters parameters, double heading)
    {
        var forward = Vec2.FromAngle(heading);
        var right = Vec2.FromAngle(heading + (Math.PI / 2));
        var thrust = afterburning && parameters.Afterburner is { } afterburner ? afterburner.Acceleration : Math.Clamp(input.Thrust, 0, 1) * parameters.Acceleration;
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

    /// <summary>
    /// The speed limit of this step: the afterburner's or the normal one. Speed left above it from an earlier burn
    /// fades at the afterburner's slowdown rate instead of being cut at once; during a dash burst it does not fade.
    /// A ship without an afterburner is held to its normal limit.
    /// </summary>
    private static double SpeedCap(ShipState state, bool afterburning, bool dashing, FlightParameters parameters, double deltaSeconds)
    {
        if (parameters.Afterburner is not { } afterburner)
        {
            return parameters.MaxSpeed;
        }

        var limit = afterburning ? afterburner.MaxSpeed : parameters.MaxSpeed;
        var fadeRate = dashing ? 0 : afterburner.Slowdown;
        var fading = state.Velocity.Length - (fadeRate * deltaSeconds);
        return Math.Max(limit, fading);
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
