using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class CameraLeadTests
{
    [Theory]
    [InlineData(100.0, 0.0, 0.5, 200.0, 50.0, 0.0)]
    [InlineData(0.0, -60.0, 0.5, 200.0, 0.0, -30.0)]
    [InlineData(600.0, 800.0, 0.5, 200.0, 120.0, 160.0)]
    [InlineData(100.0, 0.0, -1.0, 200.0, 0.0, 0.0)]
    [InlineData(0.0, 0.0, 0.5, 200.0, 0.0, 0.0)]
    public void Target_is_a_fraction_of_the_mouse_offset_up_to_the_limit(
        double mouseX, double mouseY, double fraction, double maxLength, double expectedX, double expectedY)
    {
        var target = CameraLead.Target(new Vec2(mouseX, mouseY), fraction, maxLength);

        Assert.Equal(expectedX, target.X, precision: 6);
        Assert.Equal(expectedY, target.Y, precision: 6);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(-1.0, 0.0)]
    [InlineData(1.0, 63.212056)]
    [InlineData(1000.0, 100.0)]
    public void Approach_closes_the_gap_by_the_rate_and_never_overshoots(double rateTimesSeconds, double expectedX)
    {
        var next = CameraLead.Approach(Vec2.Zero, new Vec2(100, 0), rateTimesSeconds, 1);

        Assert.Equal(expectedX, next.X, precision: 5);
        Assert.Equal(0, next.Y, precision: 6);
    }

    [Fact]
    public void Approach_does_not_depend_on_how_the_time_is_split_into_frames()
    {
        var target = new Vec2(100, 50);
        var oneStep = CameraLead.Approach(Vec2.Zero, target, 4, 0.5);
        var tenSteps = Vec2.Zero;
        for (var frame = 0; frame < 10; frame++)
        {
            tenSteps = CameraLead.Approach(tenSteps, target, 4, 0.05);
        }

        Assert.Equal(oneStep.X, tenSteps.X, precision: 6);
        Assert.Equal(oneStep.Y, tenSteps.Y, precision: 6);
    }
}
