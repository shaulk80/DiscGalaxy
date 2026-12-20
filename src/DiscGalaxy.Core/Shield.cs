namespace DiscGalaxy.Core;

/// <summary>
/// The ship's shield during a fight (<see cref="ShieldParameters"/>, decision 0045): up while the right button is held,
/// for a limited time, paid from the energy bar. However it drops (let go, time over or the bar empty), it cannot be
/// raised again until its cooldown is over. A shield that dropped by itself also waits for the button to be released;
/// a press during the cooldown that is still held raises it as soon as the cooldown is over.
/// </summary>
/// <param name="On">The shield was up in the last step.</param>
/// <param name="LockedOut">It dropped by itself, or drops in the next step: the button has to be released first.</param>
/// <param name="UpSeconds">How long it has been up without a break; 0 while it is down.</param>
/// <param name="Cooldown">Seconds until it can be raised again; 0 while it is up.</param>
public readonly record struct Shield(bool On, bool LockedOut = false, double UpSeconds = 0, double Cooldown = 0)
{
    /// <summary>Down, not locked out, no cooldown.</summary>
    public static Shield Ready => default;

    /// <summary>One step: it goes up, stays up and pays for it, or drops and starts its cooldown.</summary>
    /// <param name="held">The right button is held now.</param>
    public ShieldStep Step(bool held, EnergyBar energy, ShieldParameters parameters, double deltaSeconds)
    {
        var cooldown = Math.Max(0, Cooldown - deltaSeconds);
        if (!held || LockedOut || cooldown > 0 || energy.IsEmpty)
        {
            var lockedOut = held && (LockedOut || energy.IsEmpty);
            return new ShieldStep(new Shield(false, lockedOut, 0, On ? parameters.Cooldown : cooldown), energy);
        }

        var spent = energy.Spend(parameters.EnergyPerSecond * deltaSeconds);
        var upSeconds = UpSeconds + deltaSeconds;
        return new ShieldStep(new Shield(true, spent.IsEmpty || upSeconds >= parameters.MaxSeconds, upSeconds), spent);
    }
}
