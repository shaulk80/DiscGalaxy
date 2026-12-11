using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class VolumeCurveTests
{
    [Theory]
    [InlineData(100, 0)]
    [InlineData(50, -12.04)]
    [InlineData(10, -40)]
    [InlineData(1, -80)]
    [InlineData(0, -80)]
    [InlineData(-10, -80)]
    [InlineData(130, 0)]
    public void Percent_maps_to_decibels_by_the_squared_share(int percent, double expected)
    {
        Assert.Equal(expected, VolumeCurve.Decibels(percent), 2);
    }

    [Fact]
    public void Every_step_up_is_louder_until_full()
    {
        var levels = Enumerable.Range(1, 100).Select(VolumeCurve.Decibels).ToList();

        var louder = levels.Zip(levels.Skip(1), (quieter, next) => next > quieter);

        Assert.All(louder, Assert.True);
    }
}
