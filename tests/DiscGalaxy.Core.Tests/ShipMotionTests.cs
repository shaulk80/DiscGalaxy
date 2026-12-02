using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ShipMotionTests
{
    private static readonly ShipParameters Parameters = new(Acceleration: 100, MaxSpeed: 200, TurnRate: 2, Damping: 0.5);

    private static readonly ShipState AtRest = new(Vec2.Zero, Vec2.Zero, 0);

    [Theory]
    [InlineData(1.0, 1.0, 100.0)]
    [InlineData(0.5, 1.0, 50.0)]
    [InlineData(2.0, 1.0, 100.0)]
    [InlineData(-1.0, 1.0, 0.0)]
    [InlineData(0.0, 1.0, 0.0)]
    public void Thrust_accelerates_along_the_heading_and_is_clamped(double thrust, double seconds, double expectedSpeedBeforeDamping)
    {
        var next = ShipMotion.Step(AtRest, new ShipInput(thrust, 0), Parameters with { Damping = 0 }, seconds);

        Assert.Equal(expectedSpeedBeforeDamping, next.Velocity.X, precision: 6);
        Assert.Equal(0, next.Velocity.Y, precision: 6);
    }

    [Theory]
    [InlineData(1.0, 0.5, 1.0)]
    [InlineData(-1.0, 0.5, -1.0)]
    [InlineData(3.0, 0.5, 1.0)]
    [InlineData(0.0, 0.5, 0.0)]
    public void Turn_changes_the_heading_at_the_turn_rate_and_is_clamped(double turn, double seconds, double expectedHeading)
    {
        var next = ShipMotion.Step(AtRest, new ShipInput(0, turn), Parameters, seconds);

        Assert.Equal(expectedHeading, next.Heading, precision: 6);
    }

    [Fact]
    public void Speed_never_exceeds_the_limit()
    {
        var state = AtRest;
        for (var i = 0; i < 1000; i++)
        {
            state = ShipMotion.Step(state, new ShipInput(1, 0), Parameters with { Damping = 0 }, 0.1);
        }

        Assert.Equal(Parameters.MaxSpeed, state.Velocity.Length, precision: 6);
    }

    [Fact]
    public void Without_thrust_damping_slows_the_ship_down()
    {
        var moving = new ShipState(Vec2.Zero, new Vec2(100, 0), 0);

        var next = ShipMotion.Step(moving, new ShipInput(0, 0), Parameters, 1);

        Assert.True(next.Velocity.Length < moving.Velocity.Length);
    }

    [Fact]
    public void Position_follows_the_velocity()
    {
        var moving = new ShipState(new Vec2(10, 20), new Vec2(30, -40), 0);

        var next = ShipMotion.Step(moving, new ShipInput(0, 0), Parameters with { Damping = 0 }, 0.5);

        Assert.Equal(25, next.Position.X, precision: 6);
        Assert.Equal(0, next.Position.Y, precision: 6);
    }
}
