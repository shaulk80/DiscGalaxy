namespace DiscGalaxy.Core;

/// <summary>
/// A mine the ship laid (decision 0038): it lies still where its slot's pod was, arms after its weapon's delay, and
/// blows up when a target comes near once it is armed, or when its time runs out (<see cref="MineField"/>).
/// </summary>
/// <param name="Age">Seconds since it was laid.</param>
/// <param name="Slot">The ship's weapon slot that laid it, from 0; the cap counts per slot.</param>
public readonly record struct Mine(Vec2 Position, double Age, int Slot, MineParameters Weapon)
{
    /// <summary>A target near it sets it off.</summary>
    public bool IsArmed => Age >= Weapon.ArmSeconds;

    /// <summary>Its time ran out: it blows up on its own.</summary>
    public bool IsSpent => Age >= Weapon.LifeSeconds;

    /// <summary>Seconds until it blows up on its own.</summary>
    public double SecondsLeft => Math.Max(0, Weapon.LifeSeconds - Age);

    /// <summary>True when a target that is not broken reaches with its hull into the trigger radius.</summary>
    public bool IsTriggeredBy(ITarget target)
    {
        return !target.IsBroken && (target.NearestPoint(Position) - Position).Length <= Weapon.TriggerRadius;
    }
}
