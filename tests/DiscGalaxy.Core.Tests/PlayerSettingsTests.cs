using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class PlayerSettingsTests
{
    [Theory]
    [InlineData(false, HullBarChoice.All, false, true)]
    [InlineData(true, HullBarChoice.Enemies, true, false)]
    [InlineData(false, HullBarChoice.Player, true, true)]
    [InlineData(true, HullBarChoice.None, false, false)]
    public void Saved_settings_read_back_the_same(bool driftToggle, HullBarChoice hullBars, bool showLegend, bool cameraLead)
    {
        var settings = new PlayerSettings(70, 45, 0, driftToggle, hullBars, showLegend, cameraLead);

        var parsed = PlayerSettings.Parse(settings.ToJson());

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal(settings, parsed.Value);
    }

    [Theory]
    [InlineData("""{ "masterVolume": 60, "effectsVolume": 30, "musicVolume": 90 }""", 60, 30, 90)]
    [InlineData("""{ "effectsVolume": 30 }""", 100, 30, 100)]
    [InlineData("""{}""", 100, 100, 100)]
    [InlineData("""{ "masterVolume": 150, "effectsVolume": -5, "musicVolume": 100 }""", 100, 0, 100)]
    [InlineData("""{ "masterVolume": 50, "zoom": 2 }""", 50, 100, 100)]
    public void A_file_loads_with_defaults_for_missing_volumes_and_ends_for_volumes_out_of_range(
        string json, int master, int effects, int music)
    {
        var parsed = PlayerSettings.Parse(json);

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal(new PlayerSettings(master, effects, music), parsed.Value);
    }

    [Theory]
    [InlineData("""{ "masterVolume": 60 }""", false, HullBarChoice.All, false, true)]
    [InlineData("""{ "driftToggle": true }""", true, HullBarChoice.All, false, true)]
    [InlineData("""{ "hullBars": "enemies", "showLegend": true }""", false, HullBarChoice.Enemies, true, true)]
    [InlineData("""{ "hullBars": "None", "cameraLead": false }""", false, HullBarChoice.None, false, false)]
    [InlineData("""{ "hullBars": "friends", "driftToggle": true }""", true, HullBarChoice.All, false, true)]
    [InlineData("""{ "hullBars": "9", "driftToggle": true }""", true, HullBarChoice.All, false, true)]
    [InlineData("""{ "hullBars": ["all"], "driftToggle": true }""", true, HullBarChoice.All, false, true)]
    public void A_file_loads_with_defaults_for_missing_options_and_unknown_hull_bars(
        string json, bool driftToggle, HullBarChoice hullBars, bool showLegend, bool cameraLead)
    {
        var parsed = PlayerSettings.Parse(json).Value;

        Assert.NotNull(parsed);
        Assert.Equal((driftToggle, hullBars, showLegend, cameraLead), (parsed.DriftToggle, parsed.HullBars, parsed.ShowLegend, parsed.CameraLead));
    }

    [Theory]
    [InlineData("not json", "Settings file is not valid JSON")]
    [InlineData("""{ "masterVolume": "loud" }""", "Settings file is not valid JSON")]
    [InlineData("""{ "masterVolume": 50.5 }""", "Settings file is not valid JSON")]
    [InlineData("null", "Settings file is empty")]
    public void A_file_that_is_not_settings_fails_with_a_reason(string json, string expected)
    {
        var parsed = PlayerSettings.Parse(json);

        Assert.False(parsed.IsSuccess);
        Assert.StartsWith(expected, parsed.Error);
    }

    [Theory]
    [InlineData(VolumeChannel.Master, 40, 40, 100, 100)]
    [InlineData(VolumeChannel.Effects, 40, 100, 40, 100)]
    [InlineData(VolumeChannel.Music, 40, 100, 100, 40)]
    [InlineData(VolumeChannel.Music, 120, 100, 100, 100)]
    [InlineData(VolumeChannel.Effects, -1, 100, 0, 100)]
    public void Changing_one_volume_keeps_the_others(VolumeChannel channel, int percent, int master, int effects, int music)
    {
        var changed = PlayerSettings.Defaults.WithVolume(channel, percent);

        Assert.Equal(new PlayerSettings(master, effects, music), changed);
        Assert.Equal(Math.Clamp(percent, 0, 100), changed.Volume(channel));
    }
}
