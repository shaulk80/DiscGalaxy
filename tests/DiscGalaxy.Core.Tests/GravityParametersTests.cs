using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>A body of radius 100 at (0, 500) that pulls with 200 px/s² at its surface and nothing from 400 px above it on.</summary>
public class GravityParametersTests
{
    private static readonly GravityParameters Gravity = new(Surface: 200, Reach: 400, FallDrag: 1, BoostFade: 50);

    private static readonly Circle Body = new(new Vec2(0, 500), 100);

    [Theory]
    [InlineData(0, 400, 0, 200)]
    [InlineData(0, 200, 0, 100)]
    [InlineData(0, 0, 0, 0)]
    [InlineData(0, -300, 0, 0)]
    [InlineData(300, 500, -100, 0)]
    [InlineData(0, 700, 0, -150)]
    [InlineData(0, 450, 0, 200)]
    [InlineData(0, 500, 0, 0)]
    public void It_pulls_toward_the_middle_less_with_the_distance_from_the_surface(double x, double y, double expectedX, double expectedY)
    {
        var pull = Gravity.PullAt(new Vec2(x, y), Body);

        Assert.Equal(expectedX, pull.Acceleration.X, precision: 6);
        Assert.Equal(expectedY, pull.Acceleration.Y, precision: 6);
    }
}
