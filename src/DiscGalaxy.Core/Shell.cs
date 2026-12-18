namespace DiscGalaxy.Core;

/// <summary>
/// A shell in flight (decision 0040): it flies straight until the pilot detonates it, it touches something or its time
/// runs out (<see cref="ShellFlight"/>).
/// </summary>
/// <param name="Age">Seconds since it was fired.</param>
/// <param name="Slot">The ship's weapon slot that fired it, from 0; only a press while that slot is active detonates it.</param>
public readonly record struct Shell(Vec2 Position, Vec2 Velocity, double Age, int Slot, ShellParameters Weapon)
{
    /// <summary>A press detonates it.</summary>
    public bool IsArmed => Age >= Weapon.ArmSeconds;

    /// <summary>Seconds until it explodes on its own.</summary>
    public double SecondsLeft => Math.Max(0, Weapon.FlightSeconds - Age);
}
