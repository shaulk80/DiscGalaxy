namespace DiscGalaxy.Core;

/// <summary>
/// The ship's signature system during a fight (<see cref="SignatureParameters"/>, decision 0033). A press of F (the
/// key held now and not in the last step) starts it when its cooldown is over and the bar holds its price; otherwise
/// nothing happens. It runs, then its aftermath follows; the cooldown counts from the start.
/// </summary>
/// <param name="Running">Seconds it has left to run; 0 when it does not run.</param>
/// <param name="Afterward">Seconds its aftermath has left (Overcharge: the recharge is stopped); 0 for none.</param>
/// <param name="Cooldown">Seconds until it can start again.</param>
/// <param name="Held">F was held in the last step, so holding it does not start the system again.</param>
public readonly record struct Signature(double Running, double Afterward, double Cooldown, bool Held)
{
    /// <summary>Not running, no aftermath, no cooldown, F not held.</summary>
    public static Signature Ready => default;

    public bool IsRunning => Running > 0;

    public bool IsAfterward => Afterward > 0;

    /// <summary>Running, then its aftermath, then the rest of the cooldown, then ready.</summary>
    public SignaturePhase Phase
    {
        get
        {
            if (IsRunning)
            {
                return SignaturePhase.Running;
            }

            if (IsAfterward)
            {
                return SignaturePhase.Afterward;
            }

            return Cooldown > 0 ? SignaturePhase.Cooling : SignaturePhase.Ready;
        }
    }

    /// <summary>One step: a press starts it and pays for it; otherwise its clocks run down and its aftermath begins when it stops.</summary>
    /// <param name="held">F is held now.</param>
    /// <param name="parameters">The hull's signature system; null for a hull without one, where F does nothing.</param>
    public SignatureStep Step(bool held, EnergyBar energy, SignatureParameters? parameters, double deltaSeconds)
    {
        var cooldown = Math.Max(0, Cooldown - deltaSeconds);
        var pressed = held && !Held;
        if (pressed && parameters is not null && cooldown <= 0 && energy.Amount >= parameters.Energy)
        {
            return new SignatureStep(new Signature(parameters.Seconds, 0, parameters.Cooldown, held), energy.Spend(parameters.Energy), Started: true);
        }

        var running = Math.Max(0, Running - deltaSeconds);
        var afterward = IsRunning && running <= 0 ? parameters?.AfterSeconds ?? 0 : Math.Max(0, Afterward - deltaSeconds);
        return new SignatureStep(new Signature(running, afterward, cooldown, held), energy);
    }

    /// <summary>Stopped before its time (Ram, when it met a target): its aftermath begins now; the cooldown runs on.</summary>
    public Signature Stopped(SignatureParameters? parameters)
    {
        if (!IsRunning)
        {
            return this;
        }

        return this with { Running = 0, Afterward = parameters?.AfterSeconds ?? 0 };
    }

    /// <summary>The values of Ram while it runs; null when it does not run or the hull's system is not Ram.</summary>
    public RamParameters? Ramming(SignatureParameters? parameters)
    {
        return IsRunning && parameters is { Kind: SignatureKind.Ram, Ram: { } ram } ? ram : null;
    }

    /// <summary>The values of Reflect while it runs; null when it does not run or the hull's system is not Reflect.</summary>
    public ReflectParameters? Reflecting(SignatureParameters? parameters)
    {
        return IsRunning && parameters is { Kind: SignatureKind.Reflect, Reflect: { } reflect } ? reflect : null;
    }

    /// <summary>How many times as fast as usual the bar recharges now: Overcharge's factor while it runs, 0 in its aftermath, otherwise 1.</summary>
    public double RechargeFactor(SignatureParameters? parameters)
    {
        if (parameters is not { Kind: SignatureKind.Overcharge, Overcharge: { } overcharge })
        {
            return 1;
        }

        if (IsRunning)
        {
            return overcharge.RechargeFactor;
        }

        return IsAfterward ? 0 : 1;
    }

    /// <summary>What combined fire multiplies the energy of its shots by now: 1 while Overcharge runs, otherwise the hull's factor.</summary>
    public double CombinedFireFactor(EnergyParameters energy, SignatureParameters? parameters)
    {
        return IsRunning && parameters is { Kind: SignatureKind.Overcharge } ? 1 : energy.CombinedFireFactor;
    }
}
