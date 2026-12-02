using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ResultTests
{
    [Fact]
    public void Ok_carries_the_value_and_no_error()
    {
        var result = Result<int>.Ok(5);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Fail_carries_the_error_and_no_value()
    {
        var result = Result<string>.Fail("broken");

        Assert.False(result.IsSuccess);
        Assert.Equal("broken", result.Error);
        Assert.Null(result.Value);
    }
}
