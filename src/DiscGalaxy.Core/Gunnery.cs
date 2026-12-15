namespace DiscGalaxy.Core;

/// <summary>
/// Firing: every slot reloads on its own clock; while the button is held, every active slot that is due (a loaded
/// cannon or launcher, a beam that is not out) shoots from its gun pod (<see cref="Hardpoint"/>): a turret toward the
/// aim, a fixed mount along the nose; a cannon of several pellets fires them in a fan around that line. The shots of one step are paid together: the
/// sum of their energy, times the combined-fire factor while more than one slot is active. When the bar cannot pay
/// the sum, nothing fires (owner's answer, so a combined burst stays a decision), and a beam among them goes out
/// until the button is released.
/// </summary>
public static class Gunnery
{
    /// <param name="ship">The ship after its own step, so shots leave from where it is now.</param>
    /// <param name="targets">The targets now, for a missile's lock.</param>
    /// <param name="combinedFireFactor">What combined fire multiplies the energy by now (<see cref="Ship.CombinedFireFactor"/>).</param>
    public static Volley Fire(Ship ship, Armament armament, IReadOnlyList<ITarget> targets, WeaponInput input, double combinedFireFactor, double deltaSeconds)
    {
        var slots = armament.Slots.Select(slot => slot.Reloaded(deltaSeconds, input.Fire)).ToList();
        // The returned armament holds this list, so the lockouts and reloads set below are in it.
        var reloaded = armament with { Slots = slots };
        List<int> due = input.Fire ? [.. armament.Active.Slots(slots.Count).Where(index => slots[index].IsDue)] : [];
        if (due.Count == 0)
        {
            return Volley.Quiet(ship, reloaded);
        }

        var factor = armament.Active.IsCombined ? combinedFireFactor : 1;
        var cost = due.Sum(index => slots[index].Weapon.EnergyCost(deltaSeconds)) * factor;
        if (ship.Energy.Amount < cost)
        {
            due.ForEach(index => slots[index] = slots[index].RanDry());
            return Volley.Quiet(ship, reloaded);
        }

        var firing = due.Select(index => slots[index]).ToList();
        due.ForEach(index => slots[index] = slots[index].Fired());
        var paid = ship with { Energy = ship.Energy.Spend(cost) };
        return Shoot(paid, reloaded, firing, targets, input.Aim, deltaSeconds);
    }

    /// <summary>
    /// The target a missile from an active slot would lock if it were launched now, for the game to mark; null when
    /// no active slot holds a missile or no target is near the aim.
    /// </summary>
    public static int? LockPreview(Armament armament, IReadOnlyList<ITarget> targets, Vec2 aim)
    {
        var launcher = armament.Active.Slots(armament.Slots.Count)
            .Select(index => armament.Slots[index].Weapon.Missile)
            .FirstOrDefault(missile => missile is not null);
        return launcher is null ? null : MissileLock.Target(targets, aim, launcher.LockRadius);
    }

    /// <summary>
    /// The shots of the given slots, each from its pod along its own aim (<see cref="Hardpoint"/>); the energy is paid
    /// and the reloads started already.
    /// </summary>
    private static Volley Shoot(Ship ship, Armament armament, IReadOnlyList<WeaponSlot> firing, IReadOnlyList<ITarget> targets, Vec2 aimPoint, double deltaSeconds)
    {
        var rounds = new List<Round>();
        var beams = new List<BeamShot>();
        var missiles = new List<Missile>();
        var fired = new List<FiredShot>();
        foreach (var slot in firing)
        {
            var weapon = slot.Weapon;
            var muzzle = slot.Hardpoint.Muzzle(ship.Motion, aimPoint);
            var from = muzzle.Position;
            var aim = muzzle.Direction;
            switch (weapon.Kind)
            {
                case WeaponKind.Cannon when weapon.Cannon is { } cannon:
                    rounds.AddRange(cannon.Directions(aim).Select(direction => new Round(from, (direction * cannon.RoundSpeed) + muzzle.Velocity, cannon.RoundSeconds, cannon.Damage)));
                    fired.Add(new FiredShot(from, aim, WeaponKind.Cannon, null, cannon.Damage * cannon.Pellets, cannon.Pellets));
                    break;
                case WeaponKind.Beam when weapon.Beam is { } beam:
                    beams.Add(new BeamShot(new Segment(from, from + (aim * beam.Range)), beam.DamagePerSecond * deltaSeconds));
                    break;
                case WeaponKind.Missile when weapon.Missile is { } missile:
                    var target = MissileLock.Target(targets, aimPoint, missile.LockRadius);
                    missiles.Add(new Missile(from, aim.Angle, missile.FlightSeconds, target, missile));
                    fired.Add(new FiredShot(from, aim, WeaponKind.Missile, null, missile.Damage));
                    break;
            }
        }

        return new Volley(ship, armament, rounds, beams, missiles, fired);
    }
}
