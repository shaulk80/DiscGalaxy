namespace DiscGalaxy.Core;

/// <summary>
/// A ship system that draws energy while its key is held: the afterburner (Shift); the shield has rules of its own
/// (<see cref="Shield"/>). <see cref="On"/> says whether it worked in the last step. Once the bar runs empty under it, it is locked
/// out and stays off until the key is released, so it does not sputter on the trickle of recharge.
/// </summary>
public readonly record struct HeldSystem(bool On, bool LockedOut)
{
    public static HeldSystem Off => new(false, false);

    /// <summary>One step: on while held, not locked out and the bar is not empty; it pays its energy per second while on.</summary>
    public HeldSystemStep Step(bool held, EnergyBar energy, double energyPerSecond, double deltaSeconds)
    {
        var on = held && !LockedOut && !energy.IsEmpty;
        var spent = energy.Spend(on ? energyPerSecond * deltaSeconds : 0);
        return new HeldSystemStep(new HeldSystem(on, held && (LockedOut || spent.IsEmpty)), spent);
    }
}
