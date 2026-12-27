using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class DriftKeyTests
{
    /// <summary>A character a step: "#" is the key down, or the ship drifting; "." is not.</summary>
    [Theory]
    [InlineData(false, ".##..#.", ".##..#.")]
    [InlineData(true, ".#...#..", ".####...")]
    [InlineData(true, "####....", "########")]
    [InlineData(true, "#.#.#.", "##..##")]
    [InlineData(true, "....", "....")]
    public void The_key_drifts_while_held_or_switches_the_drift_on_each_press(bool toggles, string held, string expected)
    {
        var key = DriftKey.Released;
        var drifting = string.Empty;
        foreach (var step in held)
        {
            key = key.Step(step == '#', toggles);
            drifting += key.On ? '#' : '.';
        }

        Assert.Equal(expected, drifting);
    }
}
