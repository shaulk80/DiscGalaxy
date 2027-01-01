using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class FreshDrawTests
{
    private const int Draws = 200;

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(9)]
    public void Draws_everything_in_time_but_nothing_twice_in_a_row(int count)
    {
        var random = new Random(1);
        var drawn = new List<int> { FreshDraw.Next(count, null, random) };
        while (drawn.Count < Draws)
        {
            drawn.Add(FreshDraw.Next(count, drawn[^1], random));
        }

        Assert.Equal(Enumerable.Range(0, count), drawn.Distinct().Order());
        Assert.DoesNotContain(drawn.Zip(drawn.Skip(1)), pair => pair.First == pair.Second);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void Repeats_the_only_one_there_is(int? last)
    {
        Assert.Equal(0, FreshDraw.Next(1, last, new Random(1)));
    }
}
