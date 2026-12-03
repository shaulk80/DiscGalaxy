using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class FlightAssistTests
{
    private static readonly ShipParameters Parameters = new(
        Acceleration: 100,
        BrakeDeceleration: 50,
        StrafeAcceleration: 40,
        MaxSpeed: 200,
        TurnRate: 2,
        AssistDrag: 0,
        AssistMode: FlightAssistMode.Drag,
        AssistGrip: 3,
        AssistSteerRate: 0.4);

    private static readonly Vec2 East = new(100, 0);

    [Theory]
    [InlineData(FlightAssistMode.Drag)]
    [InlineData(FlightAssistMode.SideGrip)]
    [InlineData(FlightAssistMode.Steering)]
    public void Every_mode_applies_the_drag(FlightAssistMode mode)
    {
        var parameters = Parameters with { AssistMode = mode, AssistDrag = 0.5 };

        var next = FlightAssist.Apply(East, 0, strafing: false, parameters, 1);

        Assert.Equal(100 * Math.Exp(-0.5), next.X, precision: 6);
        Assert.Equal(0, next.Y, precision: 6);
    }

    [Fact]
    public void Drag_mode_keeps_the_flight_direction_when_the_nose_points_elsewhere()
    {
        var next = FlightAssist.Apply(East, Math.PI / 4, strafing: false, Parameters, 1);

        Assert.Equal(East, next);
    }

    [Fact]
    public void Side_grip_fades_the_sideways_speed_and_keeps_the_forward_speed()
    {
        var heading = Math.PI / 4;
        var forward = Vec2.FromAngle(heading);
        var right = Vec2.FromAngle(heading + (Math.PI / 2));

        var next = FlightAssist.Apply(East, heading, strafing: false, Parameters with { AssistMode = FlightAssistMode.SideGrip }, 1);

        Assert.Equal(East.Dot(forward), next.Dot(forward), precision: 6);
        Assert.Equal(East.Dot(right) * Math.Exp(-3), next.Dot(right), precision: 6);
    }

    [Theory]
    [InlineData(0.0, 1.0, 0.4)]
    [InlineData(0.0, -1.0, -0.4)]
    [InlineData(0.0, 0.2, 0.2)]
    [InlineData(3.0, -3.0, -3.0)]
    public void Steering_turns_the_velocity_toward_the_nose_the_short_way_and_keeps_the_speed(
        double flightAngle, double heading, double expectedAngle)
    {
        var velocity = Vec2.FromAngle(flightAngle) * 100;

        var next = FlightAssist.Apply(velocity, heading, strafing: false, Parameters with { AssistMode = FlightAssistMode.Steering }, 1);

        Assert.Equal(expectedAngle, next.Angle, precision: 6);
        Assert.Equal(100, next.Length, precision: 6);
    }

    [Fact]
    public void Steering_leaves_a_ship_at_rest_at_rest()
    {
        var next = FlightAssist.Apply(Vec2.Zero, 1, strafing: false, Parameters with { AssistMode = FlightAssistMode.Steering }, 1);

        Assert.Equal(Vec2.Zero, next);
    }

    [Theory]
    [InlineData(FlightAssistMode.SideGrip)]
    [InlineData(FlightAssistMode.Steering)]
    public void Grip_and_steering_pause_while_the_pilot_strafes(FlightAssistMode mode)
    {
        var next = FlightAssist.Apply(East, Math.PI / 4, strafing: true, Parameters with { AssistMode = mode }, 1);

        Assert.Equal(East, next);
    }
}
