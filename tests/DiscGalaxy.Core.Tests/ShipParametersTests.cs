using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ShipParametersTests
{
    [Fact]
    public void Valid_json_is_parsed()
    {
        var result = ShipParameters.Parse("""{"acceleration": 300, "maxSpeed": 500, "turnRate": 3.5, "damping": 0.2}""");

        Assert.True(result.IsSuccess);
        Assert.Equal(new ShipParameters(300, 500, 3.5, 0.2), result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"acceleration": 0, "maxSpeed": 500, "turnRate": 3, "damping": 0.2}""")]
    [InlineData("""{"acceleration": 300, "maxSpeed": -1, "turnRate": 3, "damping": 0.2}""")]
    [InlineData("""{"acceleration": 300, "maxSpeed": 500, "turnRate": 0, "damping": 0.2}""")]
    [InlineData("""{"acceleration": 300, "maxSpeed": 500, "turnRate": 3, "damping": -0.1}""")]
    [InlineData("""{"acceleration": "fast", "maxSpeed": 500, "turnRate": 3, "damping": 0.2}""")]
    public void Bad_json_returns_an_error_instead_of_throwing(string json)
    {
        var result = ShipParameters.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }
}
