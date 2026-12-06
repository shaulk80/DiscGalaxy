using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The test dash costs 25 energy, lasts 0.2 s, cools down for 1 s and takes a double tap within 0.3 s
/// (<see cref="TestShipParameters"/>). Steps are 0.1 s. Key sequences are written one character per step:
/// L for Q held (strafe -1), R for E held (strafe 1), F for W held (thrust 1), B for W and E held, "." for none.
/// </summary>
public class DashTests
{
    private const double Step = 0.1;

    private static readonly DashParameters Parameters = TestShipParameters.Default.Dash;

    [Theory]
    [InlineData("R.R", "..R")]
    [InlineData("L.L", "..L")]
    [InlineData(".R.R", "...R")]
    [InlineData("R.RR", "..R.")]
    [InlineData("RRR.R", ".....")]
    [InlineData("R...R", ".....")]
    [InlineData("RRR", "...")]
    [InlineData("R.L", "...")]
    [InlineData("R.L.R", ".....")]
    [InlineData("R.R.R", "..R..")]
    [InlineData("R.R.R.R", "..R...R")]
    public void A_double_tap_is_two_presses_of_one_side_within_the_window(string keys, string expected)
    {
        var taps = default(DoubleTap);
        var seen = new List<char>();
        foreach (var key in keys)
        {
            var step = taps.Step(Strafe(key), Parameters.DoubleTapSeconds, Step);
            taps = step.Taps;
            seen.Add(SideName(step.Side));
        }

        Assert.Equal(expected, new string([.. seen]));
    }

    [Theory]
    [InlineData("R.R", DashDirection.Right)]
    [InlineData("L.L", DashDirection.Left)]
    [InlineData("F.F", DashDirection.Forward)]
    [InlineData("B.B", DashDirection.Right)]
    [InlineData("F.B", DashDirection.Forward)]
    public void A_double_tap_starts_a_burst_that_way_and_pays_for_it_at_once(string keys, DashDirection expected)
    {
        var steps = Run(keys, 100);

        var last = steps[^1];
        Assert.Equal(expected, last.Started);
        Assert.Equal(expected, last.Dash.Direction);
        Assert.Equal(0.2, last.Dash.Burst, precision: 6);
        Assert.Equal(1, last.Dash.Cooldown, precision: 6);
        Assert.Equal(75, last.Energy.Amount, precision: 6);
    }

    [Theory]
    [InlineData(24.9, false)]
    [InlineData(25.0, true)]
    public void A_dash_starts_only_when_the_bar_holds_its_whole_price(double energy, bool expectedStart)
    {
        var steps = Run("R.R", energy);

        var last = steps[^1];
        Assert.Equal(expectedStart, last.Dash.Active);
        Assert.Equal(expectedStart ? energy - 25 : energy, last.Energy.Amount, precision: 6);
    }

    [Theory]
    [InlineData("R.R.R.R", 1)]
    [InlineData("R.R.....R.R", 1)]
    [InlineData("R.R........R.R", 2)]
    [InlineData("R.R........L.L", 2)]
    [InlineData("F.F.R.R", 1)]
    [InlineData("F.F........R.R", 2)]
    public void The_next_dash_waits_for_the_cooldown(string keys, int expectedDashes)
    {
        var steps = Run(keys, 100);

        Assert.Equal(expectedDashes, steps.Count(step => step.Started != DashDirection.None));
    }

    [Fact]
    public void The_burst_ends_after_its_seconds()
    {
        var steps = Run("R.R...", 100);

        Assert.Equal([false, false, true, true, false, false], steps.Select(step => step.Dash.Active));
        Assert.Equal(DashDirection.None, steps[^1].Dash.Direction);
    }

    private static List<DashStep> Run(string keys, double energy)
    {
        var dash = Dash.Ready;
        var bar = new EnergyBar(energy, 100);
        var steps = new List<DashStep>();
        foreach (var key in keys)
        {
            var step = dash.Step(Input(key), bar, Parameters, Step);
            dash = step.Dash;
            bar = step.Energy;
            steps.Add(step);
        }

        return steps;
    }

    private static double Strafe(char key)
    {
        return key switch
        {
            'L' => -1,
            'R' or 'B' => 1,
            _ => 0,
        };
    }

    private static ShipInput Input(char key)
    {
        var thrust = key is 'F' or 'B' ? 1 : 0;
        return ShipInput.None with { Strafe = Strafe(key), Thrust = thrust };
    }

    private static char SideName(int side)
    {
        return side switch
        {
            -1 => 'L',
            1 => 'R',
            _ => '.',
        };
    }
}
