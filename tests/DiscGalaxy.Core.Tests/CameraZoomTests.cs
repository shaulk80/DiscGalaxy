using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class CameraZoomTests
{
    private static readonly ZoomLook Look = new([1, 0.8, 0.5], Rate: 10);

    [Fact]
    public void A_fight_starts_with_the_closest_view()
    {
        Assert.Equal(new CameraZoom(0, 1), CameraZoom.Start(Look));
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 1, 2)]
    [InlineData(2, 1, 2)]
    [InlineData(2, -1, 1)]
    [InlineData(0, -1, 0)]
    [InlineData(0, 5, 2)]
    public void A_step_picks_the_next_level_and_stops_at_the_ends(int level, int wider, int expected)
    {
        var stepped = new CameraZoom(level, 0.9).Step(wider, Look);

        Assert.Equal(new CameraZoom(expected, 0.9), stepped);
    }

    [Theory]
    [InlineData(1.0, 2)]
    [InlineData(0.5, 0)]
    public void The_view_eases_to_the_level_and_settles_on_it_exactly(double from, int level)
    {
        var target = Look.Levels[level];
        var zoom = new CameraZoom(level, from).Approach(Look, 0.05);

        Assert.InRange(zoom.Scale, Math.Min(from, target) + 0.01, Math.Max(from, target) - 0.01);
        Assert.Equal(new CameraZoom(level, target), zoom.Approach(Look, 2));
    }

    [Fact]
    public void Easing_does_not_depend_on_how_the_time_is_split_into_frames()
    {
        var start = new CameraZoom(2, 1);
        var tenSteps = start;
        for (var frame = 0; frame < 10; frame++)
        {
            tenSteps = tenSteps.Approach(Look, 0.01);
        }

        Assert.Equal(start.Approach(Look, 0.1).Scale, tenSteps.Scale, precision: 6);
    }

    [Fact]
    public void A_level_that_a_reload_took_away_becomes_the_widest_left()
    {
        var zoom = new CameraZoom(2, 0.5).Approach(new ZoomLook([1, 0.8], Rate: 10), 5);

        Assert.Equal(new CameraZoom(1, 0.8), zoom);
    }
}
