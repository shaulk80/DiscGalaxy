namespace DiscGalaxy.Core;

/// <summary>
/// Firing: every slot reloads on its own clock; while the button is held, a ready weapon that the energy bar can
/// pay for fires toward the aim. With too little energy it does not fire. Until slot selection (M3 task 4), the
/// first slot is the one that fires.
/// </summary>
public static class Gunnery
{
    private const int FiringSlot = 0;

    /// <param name="ship">The ship after its own step, so rounds leave from where it is now.</param>
    public static Volley Fire(Ship ship, IReadOnlyList<WeaponSlot> slots, WeaponInput input, double deltaSeconds)
    {
        var reloaded = slots.Select(slot => slot.Reloaded(deltaSeconds)).ToList();
        var idle = new Volley(ship, reloaded, []);
        if (!input.Fire || reloaded.Count <= FiringSlot)
        {
            return idle;
        }

        var slot = reloaded[FiringSlot];
        if (!slot.IsReady || slot.Weapon.Cannon is not { } cannon || ship.Energy.Amount < cannon.EnergyPerShot)
        {
            return idle;
        }

        reloaded[FiringSlot] = slot with { ReloadLeft = cannon.Reload };
        var motion = ship.Motion;
        var velocity = (AimDirection(motion, input.Aim) * cannon.RoundSpeed) + motion.Velocity;
        var round = new Round(motion.Position, velocity, cannon.RoundSeconds, cannon.Damage);
        return new Volley(ship with { Energy = ship.Energy.Spend(cannon.EnergyPerShot) }, reloaded, [round]);
    }

    /// <summary>Unit vector from the ship toward the aim; along the nose when the aim is on the ship itself.</summary>
    public static Vec2 AimDirection(ShipState ship, Vec2 aim)
    {
        var offset = aim - ship.Position;
        var distance = offset.Length;
        return distance > 0 ? offset * (1 / distance) : Vec2.FromAngle(ship.Heading);
    }
}
