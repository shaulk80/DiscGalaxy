namespace DiscGalaxy.Core;

/// <summary>
/// The player's ship for one step: its motion, its shared energy bar, its afterburner, shield and dash, and the
/// hull points it has left. <see cref="Step"/> pays the afterburner, the shield and a dash from the bar, recharges
/// the bar, moves the ship, then bounces it off the arena's wall and asteroids. <see cref="Struck"/> takes a hit.
/// </summary>
public readonly record struct Ship(ShipState Motion, EnergyBar Energy, HeldSystem Afterburner, HeldSystem Shield, double Hull, Dash Dash)
{
    /// <summary>At the origin, at rest, nose along +X, with a full bar, a whole hull and the dash ready.</summary>
    public static Ship Start(ShipParameters parameters)
    {
        var motion = new ShipState(Vec2.Zero, Vec2.Zero, 0);
        return new Ship(motion, EnergyBar.Full(parameters.Energy.Capacity), HeldSystem.Off, HeldSystem.Off, parameters.HullPoints, Dash.Ready);
    }

    public bool IsDestroyed => Hull <= 0;

    public Ship Step(ShipInput input, ShipParameters parameters, ArenaLayout arena, double deltaSeconds)
    {
        var afterburner = Afterburner.Step(input.Afterburner, Energy, parameters.Afterburner.EnergyPerSecond, deltaSeconds);
        var shield = Shield.Step(input.Shield, afterburner.Energy, parameters.Shield.EnergyPerSecond, deltaSeconds);
        var dash = Dash.Step(input, shield.Energy, parameters.Dash, deltaSeconds);
        var energy = dash.Energy.Recharge(parameters.Energy.RechargePerSecond * deltaSeconds);
        var kicked = ShipMotion.Kick(Motion, dash.Started, parameters.Dash.Speed);
        var flown = ShipMotion.Step(kicked, input, afterburner.System.On, parameters.Flight, deltaSeconds, dash.Dash.Active);
        var motion = ArenaCollisions.Resolve(flown, parameters.HullShape, arena);
        return new Ship(motion, energy, afterburner.System, shield.System, Hull, dash.Dash);
    }

    /// <summary>
    /// A hit for that much damage. A raised shield absorbs as much of it as the bar can pay at the shield's energy
    /// per damage; the rest, or all of it with the shield down, comes off the hull.
    /// </summary>
    /// <param name="position">Where the shot met the hull or the raised shield's ring, for the hit the game shows.</param>
    /// <param name="source">What hit the ship, for the result screen; null for a hand-made hostile round.</param>
    public ShipStruck Struck(double damage, Vec2 position, ShieldParameters shield, DamageSource? source)
    {
        var absorbed = 0.0;
        var energy = Energy;
        if (Shield.On)
        {
            var price = shield.EnergyPerDamage;
            absorbed = price > 0 ? Math.Min(damage, Energy.Amount / price) : damage;
            energy = Energy.Spend(absorbed * price);
        }

        var ship = this with { Energy = energy, Hull = Math.Max(0, Hull - (damage - absorbed)) };
        return new ShipStruck(ship, new ShipHit(position, damage, absorbed, Hull - ship.Hull, ship.IsDestroyed, source));
    }
}
