using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ArenaLayoutTests
{
    private const string ValidJson = """
        {
          "radius": 2000,
          "bounce": 0.4,
          "asteroids": [
            { "x": 500, "y": -300, "radius": 80 },
            { "x": -900, "y": 100, "radius": 120 }
          ]
        }
        """;

    [Fact]
    public void Valid_json_is_parsed()
    {
        var result = ArenaLayout.Parse(ValidJson);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(2000, result.Value!.Radius);
        Assert.Equal(0.4, result.Value.Bounce);
        Assert.Equal([new Asteroid(500, -300, 80), new Asteroid(-900, 100, 120)], result.Value.Asteroids);
    }

    [Fact]
    public void The_game_arena_data_is_valid()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "arena.json");

        var result = ArenaLayout.Parse(File.ReadAllText(path));

        Assert.True(result.IsSuccess, result.Error);
    }

    [Theory]
    [InlineData("\"bounce\": 0.4", "\"bounce\": 0")]
    [InlineData("\"bounce\": 0.4", "\"bounce\": 1")]
    [InlineData("""
        { "x": 500, "y": -300, "radius": 80 },
            { "x": -900, "y": 100, "radius": 120 }
        """, "")]
    public void Edge_values_are_allowed(string validText, string edgeText)
    {
        var json = ValidJson.Replace(validText, edgeText);
        Assert.NotEqual(ValidJson, json);

        var result = ArenaLayout.Parse(json);

        Assert.True(result.IsSuccess, result.Error);
    }

    [Theory]
    [InlineData("\"radius\": 2000", "\"radius\": 0")]
    [InlineData("\"radius\": 2000,", "")]
    [InlineData("\"bounce\": 0.4", "\"bounce\": -0.1")]
    [InlineData("\"bounce\": 0.4", "\"bounce\": 1.5")]
    [InlineData("\"bounce\": 0.4", "\"bounce\": \"soft\"")]
    [InlineData("\"asteroids\": [", "\"asteroids\": null, \"unused\": [")]
    [InlineData("\"asteroids\": [", "\"unused\": [")]
    [InlineData("{ \"x\": 500, \"y\": -300, \"radius\": 80 }", "null")]
    [InlineData("\"radius\": 80", "\"radius\": 0")]
    [InlineData("\"radius\": 80", "\"radius\": -5")]
    [InlineData("\"x\": 500, ", "")]
    [InlineData("\"x\": 500", "\"x\": 1950")]
    [InlineData("\"x\": 500, \"y\": -300", "\"x\": 50, \"y\": 0")]
    public void Bad_or_missing_values_return_an_error_naming_the_arena_data(string validText, string badText)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = ArenaLayout.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Arena data", result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    public void Unusable_json_returns_an_error_instead_of_throwing(string json)
    {
        var result = ArenaLayout.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Arena data", result.Error);
    }
}
