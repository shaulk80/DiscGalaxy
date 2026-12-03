namespace DiscGalaxy.Core;

/// <summary>
/// The player's ship for one step: its motion, its shared energy bar and its afterburner. <see cref="Step"/>
/// pays the afterburner from the bar, recharges the bar, moves the ship, then bounces it off the arena's wall
/// and asteroids.
/// </summary>
public readonly record struct Ship(ShipState Motion, EnergyBar Energy, AfterburnerState Afterburner)
{
    /// <summary>At the origin, at rest, nose along +X, with a full bar.</summary>
    public static Ship Start(ShipParameters parameters)
    {
        return new Ship(new ShipState(Vec2.Zero, Vec2.Zero, 0), EnergyBar.Full(parameters.Energy.Capacity), AfterburnerState.Off);
    }

    public Ship Step(ShipInput input, ShipParameters parameters, ArenaLayout arena, double deltaSeconds)
    {
        var held = input.Afterburner;
        var burning = held && !Afterburner.LockedOut && !Energy.IsEmpty;
        var cost = burning ? parameters.Afterburner.EnergyPerSecond * deltaSeconds : 0;
        var spent = Energy.Spend(cost);
        var afterburner = new AfterburnerState(burning, held && (Afterburner.LockedOut || spent.IsEmpty));
        var energy = spent.Recharge(parameters.Energy.RechargePerSecond * deltaSeconds);
        var flown = ShipMotion.Step(Motion, input, burning, parameters, deltaSeconds);
        var motion = ArenaCollisions.Resolve(flown, parameters.HullRadius, arena);
        return new Ship(motion, energy, afterburner);
    }
}
