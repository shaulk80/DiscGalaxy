namespace DiscGalaxy.Core;

/// <summary>
/// The player's ship for one step: its motion, its shared energy bar, its afterburner, shield, dash and signature
/// system, and the hull points it has left. <see cref="Step"/> pays the afterburner, the shield, a dash and a start
/// of the signature system from the bar, recharges the bar (as fast as the signature system lets it), moves the ship
/// (a dash or a start of Ram, at the aim point, kicks it first, and it keeps its speed while either runs), then bounces it off the
/// arena's wall and asteroids. <see cref="Struck"/> takes a hit.
/// </summary>
public readonly record struct Ship(ShipState Motion, EnergyBar Energy, HeldSystem Afterburner, HeldSystem Shield, double Hull, Dash Dash)
{
    /// <summary>The hull's signature system (decision 0033); ready at the start.</summary>
    public Signature Signature { get; init; }

    /// <summary>How long the shield has been up without a break; 0 while it is down.</summary>
    public double ShieldSeconds { get; init; }

    /// <summary>At the origin, at rest, nose along +X, with a full bar, a whole hull and the dash ready.</summary>
    public static Ship Start(ShipParameters parameters)
    {
        var motion = new ShipState(Vec2.Zero, Vec2.Zero, 0);
        return new Ship(motion, EnergyBar.Full(parameters.Energy.Capacity), HeldSystem.Off, HeldSystem.Off, parameters.HullPoints, Dash.Ready);
    }

    public bool IsDestroyed => Hull <= 0;

    /// <param name="aim">The mouse point in the world, where a start of Ram sends the ship; null sends it along the nose.</param>
    public Ship Step(ShipInput input, ShipParameters parameters, ArenaLayout arena, double deltaSeconds, Vec2? aim = null)
    {
        var afterburner = Afterburner.Step(input.Afterburner, Energy, parameters.Afterburner.EnergyPerSecond, deltaSeconds);
        var shield = Shield.Step(input.Shield, afterburner.Energy, parameters.Shield.EnergyPerSecond, deltaSeconds);
        var dash = Dash.Step(input, shield.Energy, parameters.Dash, deltaSeconds);
        var signature = Signature.Step(input.Signature, dash.Energy, parameters.Signature, deltaSeconds);
        var recharge = parameters.Energy.RechargePerSecond * signature.Signature.RechargeFactor(parameters.Signature);
        var energy = signature.Energy.Recharge(recharge * deltaSeconds);
        var kicked = Kicked(dash, signature, parameters, aim);
        var ramming = signature.Signature.Ramming(parameters.Signature) is not null;
        var flown = ShipMotion.Step(kicked, input, afterburner.System.On, parameters.Flight, deltaSeconds, dash.Dash.Active || ramming);
        var motion = ArenaCollisions.Resolve(flown, parameters.HullShape, arena);
        return new Ship(motion, energy, afterburner.System, shield.System, Hull, dash.Dash)
        {
            Signature = signature.Signature,
            ShieldSeconds = shield.System.On ? ShieldSeconds + deltaSeconds : 0,
        };
    }

    /// <summary>True while Ram runs (<see cref="Signature.Ramming"/>): a target it meets now takes its damage (<see cref="Ramming"/>).</summary>
    public bool IsRamming(ShipParameters parameters)
    {
        return Signature.Ramming(parameters.Signature) is not null;
    }

    /// <summary>What combined fire multiplies the energy of its shots by now: 1 while Overcharge runs, otherwise the hull's factor.</summary>
    public double CombinedFireFactor(ShipParameters parameters)
    {
        return Signature.CombinedFireFactor(parameters.Energy, parameters.Signature);
    }

    /// <summary>The motion after the kicks of a dash and of Ram's lunge at the aim point that started in this step, the dash's first.</summary>
    private ShipState Kicked(DashStep dash, SignatureStep signature, ShipParameters parameters, Vec2? aim)
    {
        var dashed = ShipMotion.Kick(Motion, dash.Started, parameters.Dash.Speed);
        if (!signature.Started || signature.Signature.Ramming(parameters.Signature) is not { } ram)
        {
            return dashed;
        }

        return ShipMotion.Lunge(dashed, aim ?? dashed.Position, ram.Speed);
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
