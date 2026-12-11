using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class CrossfadeTests
{
    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(1, 1, 0)]
    [InlineData(-0.5, 0, 1)]
    [InlineData(1.5, 1, 0)]
    public void The_fade_starts_with_the_old_track_only_and_ends_with_the_new_one(double progress, double fadeIn, double fadeOut)
    {
        Assert.Equal(fadeIn, Crossfade.FadeIn(progress), 9);
        Assert.Equal(fadeOut, Crossfade.FadeOut(progress), 9);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.25)]
    [InlineData(0.5)]
    [InlineData(0.9)]
    public void The_power_of_both_tracks_together_stays_the_same(double progress)
    {
        var power = Math.Pow(Crossfade.FadeIn(progress), 2) + Math.Pow(Crossfade.FadeOut(progress), 2);

        Assert.Equal(1, power, 9);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0.5, -6.02)]
    [InlineData(0, -80)]
    [InlineData(0.00001, -80)]
    public void An_amplitude_share_maps_to_decibels_down_to_silence(double share, double expected)
    {
        Assert.Equal(expected, Crossfade.Decibels(share), 2);
    }
}
