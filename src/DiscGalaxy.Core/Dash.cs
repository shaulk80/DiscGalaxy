namespace DiscGalaxy.Core;

/// <summary>
/// The dash of a ship (decision 0010): a double tap of Q or E starts a short sideways burst, a double tap of W one
/// along the nose, paid from the energy bar at once. One dash at a time: it starts only when the shared cooldown is
/// over and the bar holds the whole price; otherwise nothing happens. When a side and W are double-tapped in the
/// same step, the side wins, since the dash is for dodging. <see cref="ShipMotion.Kick"/> gives the burst its
/// speed; while <see cref="Active"/>, side grip pauses and the ship keeps its speed (<see cref="ShipMotion.Step"/>).
/// </summary>
/// <param name="Direction">The direction of the running burst, or <see cref="DashDirection.None"/>.</param>
/// <param name="Burst">Seconds the running burst has left.</param>
/// <param name="Cooldown">Seconds until the next dash can start.</param>
/// <param name="SideTaps">Watches the strafe axis (Q, E) for the double tap.</param>
/// <param name="ForwardTaps">Watches the thrust (W) for the double tap.</param>
public readonly record struct Dash(DashDirection Direction, double Burst, double Cooldown, DoubleTap SideTaps, DoubleTap ForwardTaps)
{
    /// <summary>No burst, no cooldown, no tap seen.</summary>
    public static Dash Ready => default;

    public bool Active => Burst > 0;

    public DashStep Step(ShipInput input, EnergyBar energy, DashParameters parameters, double deltaSeconds)
    {
        var side = SideTaps.Step(input.Strafe, parameters.DoubleTapSeconds, deltaSeconds);
        var forward = ForwardTaps.Step(input.Thrust, parameters.DoubleTapSeconds, deltaSeconds);
        var tapped = Tapped(side.Side, forward.Side);
        var cooldown = Math.Max(0, Cooldown - deltaSeconds);
        var starts = tapped != DashDirection.None && cooldown <= 0 && energy.Amount >= parameters.EnergyPerDash;
        if (starts)
        {
            var started = new Dash(tapped, parameters.Seconds, parameters.Cooldown, side.Taps, forward.Taps);
            return new DashStep(started, energy.Spend(parameters.EnergyPerDash), tapped);
        }

        var burst = Math.Max(0, Burst - deltaSeconds);
        var direction = burst > 0 ? Direction : DashDirection.None;
        return new DashStep(new Dash(direction, burst, cooldown, side.Taps, forward.Taps), energy, DashDirection.None);
    }

    /// <param name="side">The strafe side tapped twice: -1, 1, or 0.</param>
    /// <param name="forward">1 when W was tapped twice, otherwise 0.</param>
    private static DashDirection Tapped(int side, int forward)
    {
        if (side != 0)
        {
            return side < 0 ? DashDirection.Left : DashDirection.Right;
        }

        return forward > 0 ? DashDirection.Forward : DashDirection.None;
    }
}
