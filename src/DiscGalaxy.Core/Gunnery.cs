namespace DiscGalaxy.Core;

/// <summary>
/// Firing: every slot reloads on its own clock; while the button is held, every active slot that is due (a loaded
/// cannon, launcher or pulse beam, a held beam that is not out) shoots from its gun pod (<see cref="Hardpoint"/>): a turret toward the
/// aim, a fixed mount along the nose; a cannon of several pellets and a launcher of several missiles fire them in a fan
/// around that line, and each missile of a swarm locks a target of its own (<see cref="MissileLock.Spread"/>); a mine
/// layer lays a mine at its pod unless its cap of mines is out (decision 0038). A shell gun acts only when the button is
/// pressed, not while it is held: it fires a shell, or with one in flight detonates it, free of energy (decision 0040). The
/// shots of one step are paid together: the sum of their energy, times the combined-fire factor while more than one
/// slot is active. When the bar cannot pay the sum, nothing fires (owner's answer, so a combined burst stays a
/// decision), and a held beam among them goes out until the button is released.
/// </summary>
public static class Gunnery
{
    /// <param name="ship">The ship after its own step, so shots leave from where it is now.</param>
    /// <param name="targets">The targets now, for a missile's lock.</param>
    /// <param name="combinedFireFactor">What combined fire multiplies the energy by now (<see cref="Ship.CombinedFireFactor"/>).</param>
    /// <param name="mines">The ship's mines out now: a mine layer whose slot has its cap out is not due (decision 0038); null for none.</param>
    /// <param name="shells">The ship's shells in flight now: a slot with one out fires no other, and a press detonates it; null for none.</param>
    public static Volley Fire(Ship ship, Armament armament, IReadOnlyList<ITarget> targets, WeaponInput input, double combinedFireFactor, double deltaSeconds, IReadOnlyList<Mine>? mines = null, IReadOnlyList<Shell>? shells = null)
    {
        var slots = armament.Slots.Select(slot => slot.Reloaded(deltaSeconds, input.Fire)).ToList();
        // The returned armament holds this list, so the lockouts and reloads set below are in it.
        var reloaded = armament with { Slots = slots, FireHeld = input.Fire };
        var pressed = input.Fire && !armament.FireHeld;
        var active = armament.Active.Slots(slots.Count).ToList();
        List<int> detonated = pressed ? [.. active.Where(index => ShellFlight.IsOut(shells ?? [], index))] : [];
        var quiet = Volley.Quiet(ship, reloaded) with { Detonated = detonated };
        List<int> due = input.Fire ? [.. active.Where(index => IsDue(slots[index], index, pressed, mines ?? [], shells ?? []))] : [];
        if (due.Count == 0)
        {
            return quiet;
        }

        var factor = armament.Active.IsCombined ? combinedFireFactor : 1;
        var cost = due.Sum(index => slots[index].Weapon.EnergyCost(deltaSeconds)) * factor;
        if (ship.Energy.Amount < cost)
        {
            due.ForEach(index => slots[index] = slots[index].RanDry());
            return quiet;
        }

        due.ForEach(index => slots[index] = slots[index].Fired());
        var paid = ship with { Energy = ship.Energy.Spend(cost) };
        return Shoot(paid, reloaded, due, targets, input.Aim, deltaSeconds) with { Detonated = detonated };
    }

    /// <summary>
    /// The active slot fires in this step if the bar can pay: it is loaded, it is not a mine layer at its cap, and a
    /// shell gun needs a press and no shell of its own in flight.
    /// </summary>
    private static bool IsDue(WeaponSlot slot, int index, bool pressed, IReadOnlyList<Mine> mines, IReadOnlyList<Shell> shells)
    {
        if (!slot.IsDue || IsCapped(slot, index, mines))
        {
            return false;
        }

        return slot.Weapon.Kind != WeaponKind.Shell || (pressed && !ShellFlight.IsOut(shells, index));
    }

    /// <summary>True when the slot lays mines and as many of its mines as its cap are out.</summary>
    public static bool IsCapped(WeaponSlot slot, int index, IReadOnlyList<Mine> mines)
    {
        return slot.Weapon.Mine is { } layer && MineField.Out(mines, index) >= layer.Cap;
    }

    /// <summary>
    /// The targets the missiles from the active slots would lock if they were launched now, for the game to mark: for
    /// each launcher as many of those nearest the aim as it fires missiles (<see cref="MissileLock.Targets"/>); empty
    /// when no active slot holds a launcher or no target is near the aim.
    /// </summary>
    public static IReadOnlyList<int> LockPreview(Armament armament, IReadOnlyList<ITarget> targets, Vec2 aim)
    {
        return [.. armament.Active.Slots(armament.Slots.Count)
            .Select(index => armament.Slots[index].Weapon.Missile)
            .OfType<MissileParameters>()
            .SelectMany(launcher => MissileLock.Targets(targets, aim, launcher.LockRadius, launcher.Count))
            .Distinct()];
    }

    /// <summary>
    /// The shots of the given slots, each from its pod along its own aim (<see cref="Hardpoint"/>), and the mines laid at
    /// their pods; the energy is paid and the reloads started already.
    /// </summary>
    /// <param name="firing">The indexes of the slots that fire, in <see cref="Armament.Slots"/>.</param>
    private static Volley Shoot(Ship ship, Armament armament, IReadOnlyList<int> firing, IReadOnlyList<ITarget> targets, Vec2 aimPoint, double deltaSeconds)
    {
        var rounds = new List<Round>();
        var beams = new List<BeamShot>();
        var missiles = new List<Missile>();
        var mines = new List<Mine>();
        var shells = new List<Shell>();
        var fired = new List<FiredShot>();
        foreach (var index in firing)
        {
            var slot = armament.Slots[index];
            var weapon = slot.Weapon;
            var muzzle = slot.Hardpoint.Muzzle(ship.Motion, aimPoint);
            var from = muzzle.Position;
            var aim = muzzle.Direction;
            switch (weapon.Kind)
            {
                case WeaponKind.Cannon when weapon.Cannon is { } cannon:
                    rounds.AddRange(cannon.Directions(aim).Select(direction => new Round(from, (direction * cannon.RoundSpeed) + muzzle.Velocity, cannon.RoundSeconds, cannon.Damage)));
                    fired.Add(new FiredShot(from, aim, WeaponKind.Cannon, null, cannon.Damage * cannon.Pellets, cannon.Pellets, weapon.Sound));
                    break;
                case WeaponKind.Beam when weapon.Beam is { } beam:
                    var damage = beam.Damage(deltaSeconds);
                    var loop = beam.IsHeld ? weapon.Sound ?? FightSounds.Beam : null;
                    beams.Add(new BeamShot(new Segment(from, from + (aim * beam.Range)), damage, beam.Width, loop));
                    if (!beam.IsHeld)
                    {
                        fired.Add(new FiredShot(from, aim, WeaponKind.Beam, null, damage, 1, weapon.Sound));
                    }

                    break;
                case WeaponKind.Missile when weapon.Missile is { } missile:
                    var headings = missile.Directions(aim);
                    var locks = MissileLock.Spread(targets, from, aim, headings, aimPoint, missile.LockRadius);
                    missiles.AddRange(headings.Select((heading, missileIndex) => new Missile(from, heading.Angle, missile.FlightSeconds, locks[missileIndex], missile)));
                    fired.Add(new FiredShot(from, aim, WeaponKind.Missile, null, missile.Damage * missile.Count, missile.Count, weapon.Sound));
                    break;
                case WeaponKind.Mine when weapon.Mine is { } mine:
                    mines.Add(new Mine(from, 0, index, mine));
                    fired.Add(new FiredShot(from, aim, WeaponKind.Mine, null, mine.Damage, 1, weapon.Sound));
                    break;
                case WeaponKind.Shell when weapon.Shell is { } shell:
                    shells.Add(new Shell(from, aim * shell.Speed, 0, index, shell));
                    fired.Add(new FiredShot(from, aim, WeaponKind.Shell, null, shell.Damage, 1, weapon.Sound));
                    break;
            }
        }

        return new Volley(ship, armament, rounds, beams, missiles, fired) { Mines = mines, Shells = shells };
    }
}
