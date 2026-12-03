using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ProductVersionTests
{
    [Theory]
    [InlineData("0.1.0", "0.1.0")]
    [InlineData("0.1.0+3f2a1b9c", "0.1.0")]
    [InlineData("1.2.3-beta.1+abc", "1.2.3-beta.1")]
    [InlineData(" 0.2.0 ", "0.2.0")]
    [InlineData(null, ProductVersion.Unknown)]
    [InlineData("", ProductVersion.Unknown)]
    [InlineData("   ", ProductVersion.Unknown)]
    [InlineData("+abc", ProductVersion.Unknown)]
    public void Display_drops_build_metadata(string? informationalVersion, string expected)
    {
        Assert.Equal(expected, ProductVersion.Display(informationalVersion));
    }

    [Fact]
    public void Current_comes_from_the_build()
    {
        Assert.NotEqual(ProductVersion.Unknown, ProductVersion.Current);
        Assert.DoesNotContain('+', ProductVersion.Current);
    }
}
