using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ArtCatalogTests
{
    private const string Colors = """
        {
          "playerShot": { "glow": [1, 0.5, 0.2], "core": [2.5, 2, 1] },
          "hostileShot": { "glow": [1, 0, 0], "core": [3, 1, 1] },
          "missileShot": { "glow": [1, 0, 1], "core": [2, 1, 2] }
        }
        """;

    private const string Mortar = """
        {
          "mark": {
            "fill": 0.1, "ringStrengthAtStart": 0.5, "ringStrengthAtBurst": 1, "ringWidthAtStart": 1, "ringWidthAtBurst": 2,
            "growingFill": 0.3, "growingRingStrength": 0.8, "growingRingWidth": 2
          },
          "shell": { "radius": 6, "arcGrowth": 1.2, "glowReach": 2.4, "glowStrength": 0.4, "body": [0.2, 0.1, 0.1] }
        }
        """;

    [Fact]
    public void Valid_files_parse_in_any_order()
    {
        var parsed = ArtCatalog.Parse([new DataFile("mortar.json", Mortar), new DataFile("colors.json", Colors)]);

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal([1, 0.5, 0.2], parsed.Value!.Colors.PlayerShot.Glow);
        Assert.Equal([3, 1, 1], parsed.Value.Colors.HostileShot.Core);
        Assert.Equal([1, 0, 1], parsed.Value.Colors.MissileShot.Glow);
        Assert.Equal(new MortarMarkLook(0.1, 0.5, 1, 1, 2, 0.3, 0.8, 2), parsed.Value.Mortar.Mark);
        Assert.Equal(6, parsed.Value.Mortar.Shell.Radius);
        Assert.Equal([0.2, 0.1, 0.1], parsed.Value.Mortar.Shell.Body);
    }

    [Fact]
    public void The_game_art_files_parse()
    {
        var parsed = ArtCatalog.Parse(GameDataFiles.Folder("art"));

        Assert.True(parsed.IsSuccess, parsed.Error);
    }

    [Theory]
    [InlineData("\"fill\": 0.1", "\"fill\": 1.5", "'mark.fill' must be a number from 0 to 1")]
    [InlineData("\"fill\": 0.1,", "", "fill")]
    [InlineData("\"fill\": 0.1", "\"fill\": \"red\"", "$.mark.fill")]
    [InlineData("\"ringStrengthAtStart\": 0.5", "\"ringStrengthAtStart\": -1", "'mark.ringStrengthAtStart' must be a number from 0 to 1")]
    [InlineData("\"ringStrengthAtBurst\": 1", "\"ringStrengthAtBurst\": 2", "'mark.ringStrengthAtBurst' must be a number from 0 to 1")]
    [InlineData("\"ringWidthAtStart\": 1", "\"ringWidthAtStart\": 0", "'mark.ringWidthAtStart' must be a positive number")]
    [InlineData("\"ringWidthAtBurst\": 2", "\"ringWidthAtBurst\": 0", "'mark.ringWidthAtBurst' must be a positive number")]
    [InlineData("\"growingFill\": 0.3", "\"growingFill\": 3", "'mark.growingFill' must be a number from 0 to 1")]
    [InlineData("\"growingRingStrength\": 0.8", "\"growingRingStrength\": 8", "'mark.growingRingStrength' must be a number from 0 to 1")]
    [InlineData("\"growingRingWidth\": 2", "\"growingRingWidth\": -2", "'mark.growingRingWidth' must be a positive number")]
    [InlineData("\"radius\": 6", "\"radius\": 0", "'shell.radius' must be a positive number")]
    [InlineData("\"arcGrowth\": 1.2", "\"arcGrowth\": -1", "'shell.arcGrowth' must be zero or a positive number")]
    [InlineData("\"glowReach\": 2.4", "\"glowReach\": 0", "'shell.glowReach' must be a positive number")]
    [InlineData("\"glowStrength\": 0.4", "\"glowStrength\": 4", "'shell.glowStrength' must be a number from 0 to 1")]
    [InlineData("[0.2, 0.1, 0.1]", "[0.2, 0.1]", "'shell.body' must be a color")]
    [InlineData("[0.2, 0.1, 0.1]", "[0.2, 0.1, -0.1]", "'shell.body' must be a color")]
    [InlineData("[0.2, 0.1, 0.1]", "null", "'shell.body' must be a color")]
    [InlineData(Mortar, "{ \"mark\": null, \"shell\": null }", "'mark' must be an object")]
    [InlineData(Mortar, "{", "is not valid JSON")]
    [InlineData(Mortar, "null", "is empty")]
    public void A_bad_value_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Changed(Mortar, good, bad))], "mortar.json", expected);
    }

    [Theory]
    [InlineData("[1, 0.5, 0.2]", "[1, 0.5, 0.2, 1]", "'playerShot.glow' must be a color")]
    [InlineData("[3, 1, 1]", "[]", "'hostileShot.core' must be a color")]
    [InlineData("{ \"glow\": [1, 0, 1], \"core\": [2, 1, 2] }", "null", "'missileShot' must be an object")]
    public void A_bad_shared_color_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Changed(Colors, good, bad)), new DataFile("mortar.json", Mortar)], "colors.json", expected);
    }

    [Fact]
    public void A_missing_file_is_refused_by_name()
    {
        AssertRefused([new DataFile("colors.json", Colors)], "mortar.json", "is missing");
    }

    [Fact]
    public void A_file_that_no_effect_reads_is_refused_by_name()
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("morter.json", Mortar)], "morter.json", "no effect reads it");
    }

    private static string Changed(string json, string good, string bad)
    {
        Assert.Contains(good, json);
        return json.Replace(good, bad);
    }

    private static void AssertRefused(IReadOnlyList<DataFile> files, string file, string expected)
    {
        var parsed = ArtCatalog.Parse(files);

        Assert.False(parsed.IsSuccess);
        Assert.Contains($"Art file {file}", parsed.Error);
        Assert.Contains(expected, parsed.Error);
    }
}
