namespace DiscGalaxy.Core;

/// <summary>
/// Firing: every slot reloads on its own clock; while the button is held, the firing slot's weapon shoots toward
/// the aim if the energy bar can pay for it. A cannon fires a round and a missile launcher a missile when loaded;
/// a beam burns every step, and when the bar cannot pay a step it goes out until the button is released. Until
/// slot selection (M3 task 4), the first slot is the one that fires.
/// </summary>
public static class Gunnery
{
    private const int FiringSlot = 0;

    /// <param name="ship">The ship after its own step, so shots leave from where it is now.</param>
    /// <param name="drones">The drones now, for a missile's lock.</param>
    public static Volley Fire(Ship ship, IReadOnlyList<WeaponSlot> slots, IReadOnlyList<Drone> drones, WeaponInput input, double deltaSeconds)
    {
        var reloaded = slots.Select(slot => slot.Reloaded(deltaSeconds, input.Fire)).ToList();
        if (!input.Fire || reloaded.Count <= FiringSlot)
        {
            return Volley.Quiet(ship, reloaded);
        }

        var aim = AimDirection(ship.Motion, input.Aim);
        var weapon = reloaded[FiringSlot].Weapon;
        return weapon.Kind switch
        {
            WeaponKind.Cannon when weapon.Cannon is { } cannon => FireCannon(ship, reloaded, cannon, aim),
            WeaponKind.Beam when weapon.Beam is { } beam => FireBeam(ship, reloaded, beam, aim, deltaSeconds),
            WeaponKind.Missile when weapon.Missile is { } missile => FireMissile(ship, reloaded, missile, aim, MissileLock.Target(drones, input.Aim, missile.LockRadius)),
            _ => Volley.Quiet(ship, reloaded),
        };
    }

    /// <summary>
    /// The drone a missile from the firing slot would lock if it were launched now, for the game to mark; null when
    /// the firing slot holds no missile or no drone is near the aim.
    /// </summary>
    public static int? LockPreview(IReadOnlyList<WeaponSlot> slots, IReadOnlyList<Drone> drones, Vec2 aim)
    {
        if (slots.Count <= FiringSlot || slots[FiringSlot].Weapon is not { Kind: WeaponKind.Missile, Missile: { } missile })
        {
            return null;
        }

        return MissileLock.Target(drones, aim, missile.LockRadius);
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
        if (PaidShot(ship, slots, cannon.Reload, cannon.EnergyPerShot) is not { } paid)
        {
            return Volley.Quiet(ship, slots);
        }

        var motion = ship.Motion;
        var velocity = (aim * cannon.RoundSpeed) + motion.Velocity;
        var round = new Round(motion.Position, velocity, cannon.RoundSeconds, cannon.Damage);
        return Volley.Quiet(paid, slots) with { Rounds = [round] };
    }

    /// <param name="slots">The slots after reloading; the firing slot is changed in place.</param>
    /// <param name="target">The drone the missile locks, or null to fly straight.</param>
    private static Volley FireMissile(Ship ship, List<WeaponSlot> slots, MissileParameters weapon, Vec2 aim, int? target)
    {
        if (PaidShot(ship, slots, weapon.Reload, weapon.EnergyPerShot) is not { } paid)
        {
            return Volley.Quiet(ship, slots);
        }

        var missile = new Missile(ship.Motion.Position, aim.Angle, weapon.FlightSeconds, target, weapon);
        return Volley.Quiet(paid, slots) with { Missiles = [missile] };
    }

    /// <summary>
    /// The ship after paying for one shot of the firing slot, which then starts its reload; null, with the slot
    /// unchanged, when it is not loaded or the bar cannot pay.
    /// </summary>
    /// <param name="slots">The slots after reloading; the firing slot is changed in place.</param>
    private static Ship? PaidShot(Ship ship, List<WeaponSlot> slots, double reload, double energyPerShot)
    {
        var slot = slots[FiringSlot];
        if (!slot.IsReady || ship.Energy.Amount < energyPerShot)
        {
            return null;
        }

        slots[FiringSlot] = slot with { ReloadLeft = reload };
        return ship with { Energy = ship.Energy.Spend(energyPerShot) };
    }

    /// <param name="slots">The slots after reloading; the firing slot is changed in place.</param>
    private static Volley FireBeam(Ship ship, List<WeaponSlot> slots, BeamParameters beam, Vec2 aim, double deltaSeconds)
    {
        var slot = slots[FiringSlot];
        var cost = beam.EnergyPerSecond * deltaSeconds;
        if (slot.LockedOut || ship.Energy.Amount < cost)
        {
            slots[FiringSlot] = slot with { LockedOut = true };
            return Volley.Quiet(ship, slots);
        }

        var from = ship.Motion.Position;
        var shot = new BeamShot(new Segment(from, from + (aim * beam.Range)), beam.DamagePerSecond * deltaSeconds);
        return Volley.Quiet(ship with { Energy = ship.Energy.Spend(cost) }, slots) with { Beams = [shot] };
    }
}
