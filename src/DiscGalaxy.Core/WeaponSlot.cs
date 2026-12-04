namespace DiscGalaxy.Core;

/// <summary>One weapon slot of the ship during a fight: its weapon and the time until it can fire again.</summary>
public readonly record struct WeaponSlot(WeaponParameters Weapon, double ReloadLeft)
{
    /// <summary>Rounding slack: a reload of 0.2 s counted down in steps of 1/60 s may end a hair above zero.</summary>
    private const double Tolerance = 1e-9;

    public bool IsReady => ReloadLeft <= Tolerance;

    /// <summary>Each slot reloads on its own clock, whether or not it is the one firing.</summary>
    public WeaponSlot Reloaded(double deltaSeconds)
    {
        return this with { ReloadLeft = Math.Max(0, ReloadLeft - deltaSeconds) };
    }
}
