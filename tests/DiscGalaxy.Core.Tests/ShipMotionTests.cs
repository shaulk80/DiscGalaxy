using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ShipMotionTests
{
    private static readonly FlightParameters Parameters = TestShipParameters.Default.Flight;

    private static readonly FlightParameters NoDrag = TestShipParameters.NoDrag.Flight;

    private static readonly ShipState AtRest = new(Vec2.Zero, Vec2.Zero, 0);

    [Theory]
    [InlineData(1.0, 100.0)]
    [InlineData(0.5, 50.0)]
    [InlineData(2.0, 100.0)]
    [InlineData(-1.0, 0.0)]
    [InlineData(0.0, 0.0)]
    public void Thrust_accelerates_along_the_heading_and_is_clamped(double thrust, double expectedSpeed)
    {
        var next = ShipMotion.Step(AtRest, ShipInput.None with { Thrust = thrust }, false, NoDrag, 1);

        Assert.Equal(expectedSpeed, next.Velocity.X, precision: 6);
        Assert.Equal(0, next.Velocity.Y, precision: 6);
    }

    [Theory]
    [InlineData(1.0, 0.0, 0.0, 40.0)]
    [InlineData(-1.0, 0.0, 0.0, -40.0)]
    [InlineData(3.0, 0.0, 0.0, 40.0)]
    [InlineData(0.5, 0.0, 0.0, 20.0)]
    [InlineData(1.0, Math.PI / 2, -40.0, 0.0)]
    [InlineData(-1.0, Math.PI, 0.0, 40.0)]
    public void Strafe_pushes_to_the_side_of_the_heading_and_is_clamped(double strafe, double heading, double expectedX, double expectedY)
    {
        var start = AtRest with { Heading = heading };

        var next = ShipMotion.Step(start, ShipInput.None with { Strafe = strafe }, false, NoDrag, 1);

        Assert.Equal(expectedX, next.Velocity.X, precision: 6);
        Assert.Equal(expectedY, next.Velocity.Y, precision: 6);
        Assert.Equal(heading, next.Heading, precision: 6);
    }

    [Theory]
    [InlineData(1.0, false, 50.0)]
    [InlineData(0.5, false, 75.0)]
    [InlineData(2.0, false, 50.0)]
    [InlineData(-1.0, false, 100.0)]
    [InlineData(1.0, true, 50.0)]
    public void Brake_slows_the_ship_against_its_velocity_and_is_clamped(double brake, bool drift, double expectedSpeed)
    {
        // Heading east, flying north: the brake acts on the velocity, not along the heading.
        var moving = new ShipState(Vec2.Zero, new Vec2(0, -100), 0);

        var next = ShipMotion.Step(moving, ShipInput.None with { Brake = brake, Drift = drift }, false, NoDrag, 1);

        Assert.Equal(0, next.Velocity.X, precision: 6);
        Assert.Equal(-expectedSpeed, next.Velocity.Y, precision: 6);
    }

    [Theory]
    [InlineData(30.0)]
    [InlineData(50.0)]
    public void Brake_stops_the_ship_but_never_reverses_it(double startSpeed)
    {
        var moving = new ShipState(Vec2.Zero, new Vec2(startSpeed, 0), 0);

        var next = ShipMotion.Step(moving, ShipInput.None with { Brake = 1 }, false, NoDrag, 1);

        Assert.Equal(Vec2.Zero, next.Velocity);
    }

    [Theory]
    [InlineData(false, 60.653066)]
    [InlineData(true, 100.0)]
    public void Flight_assist_drags_the_ship_and_drift_keeps_its_momentum(bool drift, double expectedSpeed)
    {
        var moving = new ShipState(Vec2.Zero, new Vec2(100, 0), 0);

        var next = ShipMotion.Step(moving, ShipInput.None with { Drift = drift }, false, Parameters, 1);

        Assert.Equal(expectedSpeed, next.Velocity.X, precision: 5);
        Assert.Equal(0, next.Velocity.Y, precision: 6);
    }

    [Theory]
    [InlineData(FlightAssistMode.Drag)]
    [InlineData(FlightAssistMode.SideGrip)]
    [InlineData(FlightAssistMode.Steering)]
    public void Drift_slips_free_of_every_assist_mode(FlightAssistMode mode)
    {
        // Nose north-east, flying east: grip or steering would bend the flight if assist were on.
        var moving = new ShipState(Vec2.Zero, new Vec2(100, 0), Math.PI / 4);

        var next = ShipMotion.Step(moving, ShipInput.None with { Drift = true }, false, Parameters with { AssistMode = mode }, 1);

        Assert.Equal(100, next.Velocity.X, precision: 6);
        Assert.Equal(0, next.Velocity.Y, precision: 6);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(60)]
    [InlineData(144)]
    public void Assist_drag_does_not_depend_on_the_frame_rate(int stepsPerSecond)
    {
        var state = new ShipState(Vec2.Zero, new Vec2(100, 0), 0);
        for (var step = 0; step < stepsPerSecond; step++)
        {
            state = ShipMotion.Step(state, ShipInput.None, false, Parameters, 1.0 / stepsPerSecond);
        }

        Assert.Equal(60.653066, state.Velocity.Length, precision: 5);
    }

    [Theory]
    [InlineData(1.0, 0.5, 1.0)]
    [InlineData(-1.0, 0.5, -1.0)]
    [InlineData(3.0, 0.5, 1.0)]
    [InlineData(0.0, 0.5, 0.0)]
    public void Turn_changes_the_heading_at_the_turn_rate_and_is_clamped(double turn, double seconds, double expectedHeading)
    {
        var next = ShipMotion.Step(AtRest, ShipInput.None with { Turn = turn }, false, Parameters, seconds);

        Assert.Equal(expectedHeading, next.Heading, precision: 6);
    }

    [Theory]
    [InlineData(false, false, 200.0)]
    [InlineData(true, false, 200.0)]
    [InlineData(false, true, 400.0)]
    [InlineData(true, true, 400.0)]
    public void Speed_never_exceeds_the_limit_with_thrust_and_strafe(bool drift, bool afterburning, double expectedSpeed)
    {
        var input = new ShipInput(Thrust: 1, Brake: 0, Turn: 0, Strafe: 1, Drift: drift, Afterburner: afterburning);
        var state = AtRest;
        for (var i = 0; i < 1000; i++)
        {
            state = ShipMotion.Step(state, input, afterburning, NoDrag, 0.1);
        }

        Assert.Equal(expectedSpeed, state.Velocity.Length, precision: 6);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(1.0, 0.0)]
    [InlineData(0.0, Math.PI / 2)]
    public void Afterburner_pushes_along_the_nose_with_or_without_thrust(double thrust, double heading)
    {
        var start = AtRest with { Heading = heading };

        var next = ShipMotion.Step(start, ShipInput.None with { Thrust = thrust }, true, NoDrag, 0.5);

        var expected = Vec2.FromAngle(heading) * 150;
        Assert.Equal(expected.X, next.Velocity.X, precision: 6);
        Assert.Equal(expected.Y, next.Velocity.Y, precision: 6);
    }

    [Theory]
    [InlineData(400.0, 0.0, 1.0, 300.0)]
    [InlineData(400.0, 0.0, 0.5, 350.0)]
    [InlineData(250.0, 0.0, 1.0, 200.0)]
    [InlineData(400.0, 1.0, 1.0, 300.0)]
    public void Speed_above_the_normal_limit_fades_at_the_slowdown_rate_after_a_burn_even_with_thrust(
        double startSpeed, double thrust, double seconds, double expectedSpeed)
    {
        var moving = new ShipState(Vec2.Zero, new Vec2(startSpeed, 0), 0);

        var next = ShipMotion.Step(moving, ShipInput.None with { Thrust = thrust }, false, NoDrag, seconds);

        Assert.Equal(expectedSpeed, next.Velocity.Length, precision: 6);
    }

    [Theory]
    [InlineData(0.0, 0.0, 0.0, DashDirection.Right, 0.0, 300.0)]
    [InlineData(0.0, 0.0, 0.0, DashDirection.Left, 0.0, -300.0)]
    [InlineData(100.0, 0.0, 0.0, DashDirection.Right, 100.0, 300.0)]
    [InlineData(0.0, 400.0, 0.0, DashDirection.Right, 0.0, 400.0)]
    [InlineData(0.0, -200.0, 0.0, DashDirection.Right, 0.0, 300.0)]
    [InlineData(50.0, 60.0, 0.0, DashDirection.None, 50.0, 60.0)]
    [InlineData(0.0, 0.0, Math.PI / 2, DashDirection.Right, -300.0, 0.0)]
    [InlineData(0.0, 0.0, 0.0, DashDirection.Forward, 300.0, 0.0)]
    [InlineData(100.0, 50.0, 0.0, DashDirection.Forward, 300.0, 50.0)]
    [InlineData(500.0, 0.0, 0.0, DashDirection.Forward, 500.0, 0.0)]
    [InlineData(-200.0, 0.0, 0.0, DashDirection.Forward, 300.0, 0.0)]
    [InlineData(0.0, 0.0, Math.PI / 2, DashDirection.Forward, 0.0, 300.0)]
    public void Kick_sets_the_speed_along_the_dash_and_keeps_the_speed_across_it(
        double velocityX, double velocityY, double heading, DashDirection direction, double expectedX, double expectedY)
    {
        var start = new ShipState(Vec2.Zero, new Vec2(velocityX, velocityY), heading);

        var kicked = ShipMotion.Kick(start, direction, 300);

        Assert.Equal(expectedX, kicked.Velocity.X, precision: 6);
        Assert.Equal(expectedY, kicked.Velocity.Y, precision: 6);
    }

    [Theory]
    [InlineData(FlightAssistMode.SideGrip, true, 300.0)]
    [InlineData(FlightAssistMode.Steering, true, 300.0)]
    [InlineData(FlightAssistMode.SideGrip, false, 14.936)]
    public void A_dash_burst_pauses_the_side_grip_and_steering(FlightAssistMode mode, bool dashing, double expectedSideSpeed)
    {
        // Side grip 3 per second for 1 s leaves e^-3 of the sideways speed.
        var sliding = new ShipState(Vec2.Zero, new Vec2(0, 300), 0);

        var next = ShipMotion.Step(sliding, ShipInput.None, false, NoDrag with { AssistMode = mode }, 1, dashing);

        Assert.Equal(expectedSideSpeed, next.Velocity.Y, precision: 3);
    }

    [Theory]
    [InlineData(true, 500.0)]
    [InlineData(false, 450.0)]
    public void A_dash_burst_keeps_speed_above_the_limit_from_fading(bool dashing, double expectedSpeed)
    {
        var fast = new ShipState(Vec2.Zero, new Vec2(0, 500), 0);

        var next = ShipMotion.Step(fast, ShipInput.None with { Thrust = 1 }, false, NoDrag, 0.5, dashing);

        Assert.Equal(expectedSpeed, next.Velocity.Length, precision: 6);
    }

    /// <summary>A pull of 40 down the screen adds to the push of the engine; the brake, stronger than the pull, holds the ship still.</summary>
    [Theory]
    [InlineData(0.0, 0.0, 0.0, 40.0)]
    [InlineData(1.0, 0.0, 100.0, 40.0)]
    [InlineData(0.0, 1.0, 0.0, 0.0)]
    public void Gravity_adds_to_the_engines(double thrust, double brake, double expectedX, double expectedY)
    {
        var next = ShipMotion.Step(AtRest, ShipInput.None with { Thrust = thrust, Brake = brake }, false, NoDrag, 1, pull: new Pull(new Vec2(0, 40), 0, 50));

        Assert.Equal(expectedX, next.Velocity.X, precision: 6);
        Assert.Equal(expectedY, next.Velocity.Y, precision: 6);
    }

    /// <summary>
    /// At full thrust and at the speed limit of 200 or above it, for half a second: a pull of 40 along the way raises the limit by 20.
    /// The boost of an earlier dive fades by 50 per second, speed above it by 100 per second. An enemy has no afterburner and keeps its limit.
    /// </summary>
    [Theory]
    [InlineData(200, 0, 40, true, 220)]
    [InlineData(220, 20, 40, true, 240)]
    [InlineData(280, 80, 0, true, 255)]
    [InlineData(280, 80, -20, true, 255)]
    [InlineData(280, 0, 0, true, 230)]
    [InlineData(200, 0, 40, false, 200)]
    public void A_dive_takes_the_ship_past_its_speed_limit(double speed, double boost, double pull, bool hasAfterburner, double expectedSpeed)
    {
        var flight = hasAfterburner ? NoDrag : NoDrag with { Afterburner = null };
        var diving = new ShipState(Vec2.Zero, new Vec2(speed, 0), 0) { Boost = boost };

        var next = ShipMotion.Step(diving, ShipInput.None with { Thrust = 1 }, false, flight, 0.5, pull: new Pull(new Vec2(pull, 0), 0, 50));

        Assert.Equal(expectedSpeed, next.Velocity.X, precision: 6);
    }

    [Fact]
    public void Position_follows_the_velocity()
    {
        var moving = new ShipState(new Vec2(10, 20), new Vec2(30, -40), 0);

        var next = ShipMotion.Step(moving, ShipInput.None, false, NoDrag, 0.5);

        Assert.Equal(25, next.Position.X, precision: 6);
        Assert.Equal(0, next.Position.Y, precision: 6);
    }

    /// <summary>Without an afterburner (an enemy) Shift does nothing and speed above the limit is cut at once.</summary>
    [Theory]
    [InlineData(false, 300)]
    [InlineData(true, 0)]
    public void A_ship_without_an_afterburner_is_held_to_its_limit(bool afterburning, double startSpeed)
    {
        var flight = NoDrag with { Afterburner = null };
        var start = new ShipState(Vec2.Zero, new Vec2(startSpeed, 0), 0);

        var next = ShipMotion.Step(start, ShipInput.None with { Thrust = 0.5 }, afterburning, flight, 1);

        Assert.Equal(Math.Min(startSpeed + 50, flight.MaxSpeed), next.Velocity.X, precision: 6);
    }
}
