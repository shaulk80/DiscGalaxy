namespace DiscGalaxy.Core;

/// <summary>
/// The player's ship for one step: its motion, its shared energy bar, its afterburner, shield, dash and signature
/// system, and the hull points it has left. <see cref="Step"/> pays the afterburner, the shield, a dash and a start
/// of the signature system from the bar, recharges the bar (as fast as the signature system lets it, and not at all while the shield is up), moves the ship
/// (a dash or a start of Ram, at the aim point, kicks it first, and it keeps its speed while either runs; the gravity of a planet or a star pulls it), then bounces it off the
/// arena's wall and obstacles, where an impact on the planet hurts it (<see cref="PlanetLanding"/>). <see cref="Struck"/> takes a hit.
/// </summary>
public readonly record struct Ship(ShipState Motion, EnergyBar Energy, HeldSystem Afterburner, Shield Shield, double Hull, Dash Dash)
{
    /// <summary>The hull's signature system (decision 0033); ready at the start.</summary>
    public Signature Signature { get; init; }

    /// <summary>At the place, at rest, nose along +X, with a full bar, a whole hull and the dash ready.</summary>
    /// <param name="place">Where the arena starts it (<see cref="ArenaLayout.ShipStart"/>); left out, the origin.</param>
    public static Ship Start(ShipParameters parameters, Vec2 place = default)
    {
        var motion = new ShipState(place, Vec2.Zero, 0);
        return new Ship(motion, EnergyBar.Full(parameters.Energy.Capacity), HeldSystem.Off, Shield.Ready, parameters.HullPoints, Dash.Ready);
    }

    public bool IsDestroyed => Hull <= 0;

    /// <param name="aim">The mouse point in the world, where a start of Ram sends the ship; null sends it along the nose.</param>
    public Ship Step(ShipInput input, ShipParameters parameters, ArenaLayout arena, double deltaSeconds, Vec2? aim = null)
    {
        return PlanetLanding.Resolve(Flown(input, parameters, arena, deltaSeconds, aim), parameters, arena).Ship;
    }

    /// <summary>The ship after its step but for the bounces: it may overlap the wall or an obstacle (<see cref="PlanetLanding.Resolve"/>).</summary>
    internal Ship Flown(ShipInput input, ShipParameters parameters, ArenaLayout arena, double deltaSeconds, Vec2? aim)
    {
        var afterburner = Afterburner.Step(input.Afterburner, Energy, parameters.Afterburner.EnergyPerSecond, deltaSeconds);
        var shield = Shield.Step(input.Shield, afterburner.Energy, parameters.Shield, deltaSeconds);
        var dash = Dash.Step(input, shield.Energy, parameters.Dash, deltaSeconds);
        var signature = Signature.Step(input.Signature, dash.Energy, parameters.Signature, deltaSeconds);
        var recharge = shield.Shield.On ? 0 : parameters.Energy.RechargePerSecond * signature.Signature.RechargeFactor(parameters.Signature);
        var energy = signature.Energy.Recharge(recharge * deltaSeconds);
        var kicked = Kicked(dash, signature, parameters, aim);
        var ramming = signature.Signature.Ramming(parameters.Signature) is not null;
        var motion = ShipMotion.Step(kicked, input, afterburner.System.On, parameters.Flight, deltaSeconds, dash.Dash.Active || ramming, arena.PullAt(kicked.Position));
        return new Ship(motion, energy, afterburner.System, shield.Shield, Hull, dash.Dash)
        {
            Signature = signature.Signature,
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
