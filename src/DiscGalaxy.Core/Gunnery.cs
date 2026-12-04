namespace DiscGalaxy.Core;

/// <summary>
/// Firing: every slot reloads on its own clock; while the button is held, the firing slot's weapon shoots toward
/// the aim if the energy bar can pay for it. A cannon fires a round when loaded; a beam burns every step, and
/// when the bar cannot pay a step it goes out until the button is released. Until slot selection (M3 task 4), the
/// first slot is the one that fires.
/// </summary>
public static class Gunnery
{
    private const int FiringSlot = 0;

    /// <param name="ship">The ship after its own step, so shots leave from where it is now.</param>
    public static Volley Fire(Ship ship, IReadOnlyList<WeaponSlot> slots, WeaponInput input, double deltaSeconds)
    {
        var reloaded = slots.Select(slot => slot.Reloaded(deltaSeconds, input.Fire)).ToList();
        if (!input.Fire || reloaded.Count <= FiringSlot)
        {
            return new Volley(ship, reloaded, [], []);
        }

        var aim = AimDirection(ship.Motion, input.Aim);
        var weapon = reloaded[FiringSlot].Weapon;
        return weapon.Kind switch
        {
            WeaponKind.Cannon when weapon.Cannon is { } cannon => FireCannon(ship, reloaded, cannon, aim),
            WeaponKind.Beam when weapon.Beam is { } beam => FireBeam(ship, reloaded, beam, aim, deltaSeconds),
            _ => new Volley(ship, reloaded, [], []),
        };
    }

    /// <summary>Unit vector from the ship toward the aim; along the nose when the aim is on the ship itself.</summary>
    public static Vec2 AimDirection(ShipState ship, Vec2 aim)
    {
        var offset = aim - ship.Position;
        var distance = offset.Length;
        return distance > 0 ? offset * (1 / distance) : Vec2.FromAngle(ship.Heading);
    }

    /// <param name="slots">The slots after reloading; the firing slot is changed in place.</param>
    private static Volley FireCannon(Ship ship, List<WeaponSlot> slots, CannonParameters cannon, Vec2 aim)
    {
        var slot = slots[FiringSlot];
        if (!slot.IsReady || ship.Energy.Amount < cannon.EnergyPerShot)
        {
            return new Volley(ship, slots, [], []);
        }

        slots[FiringSlot] = slot with { ReloadLeft = cannon.Reload };
        var motion = ship.Motion;
        var velocity = (aim * cannon.RoundSpeed) + motion.Velocity;
        var round = new Round(motion.Position, velocity, cannon.RoundSeconds, cannon.Damage);
        return new Volley(ship with { Energy = ship.Energy.Spend(cannon.EnergyPerShot) }, slots, [round], []);
    }

    /// <param name="slots">The slots after reloading; the firing slot is changed in place.</param>
    private static Volley FireBeam(Ship ship, List<WeaponSlot> slots, BeamParameters beam, Vec2 aim, double deltaSeconds)
    {
        var slot = slots[FiringSlot];
        var cost = beam.EnergyPerSecond * deltaSeconds;
        if (slot.LockedOut || ship.Energy.Amount < cost)
        {
            slots[FiringSlot] = slot with { LockedOut = true };
            return new Volley(ship, slots, [], []);
        }

        var from = ship.Motion.Position;
        var shot = new BeamShot(new Segment(from, from + (aim * beam.Range)), beam.DamagePerSecond * deltaSeconds);
        return new Volley(ship with { Energy = ship.Energy.Spend(cost) }, slots, [], [shot]);
    }
}
