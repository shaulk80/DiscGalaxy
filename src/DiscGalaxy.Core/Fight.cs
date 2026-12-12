namespace DiscGalaxy.Core;

/// <summary>
/// Everything that changes during a fight: the player's ship, its weapon slots and the set that fires, the targets
/// (practice drones and turrets, enemy ships), the rounds and missiles in flight (the hostile rounds apart), and the
/// time since the start. <see cref="Step"/> flies the ship, moves the targets (drones along their patrols, enemies
/// as their behavior steers them), bumps ship and targets apart, takes the pickups the ship touches, lets the targets' strikes hit the ship, fires, applies the beams' hits, moves the rounds
/// and the missiles and applies theirs, then lets the targets' guns fire and their rounds hit. Once the fight has an <see cref="Outcome"/>, nothing moves any more, nor during the tactical
/// pause (<see cref="Paused"/>), which only lets the active weapons change.
/// </summary>
/// <param name="Targets">The drones and enemies, in the order the fight plan lists them (<see cref="FightPlan.Targets"/>).</param>
/// <param name="HostileRounds">The targets' rounds in flight; they hurt only the player's ship.</param>
/// <param name="Seconds">Time since the fight started; the drones' patrols follow it.</param>
public sealed record Fight(Ship Ship, Armament Armament, IReadOnlyList<ITarget> Targets, IReadOnlyList<Round> Rounds, IReadOnlyList<Missile> Missiles, IReadOnlyList<Round> HostileRounds, double Seconds)
{
    /// <param name="weapons">The weapons in the ship's slots, in slot order (<see cref="WeaponCatalog.Arm"/>); all start loaded, the first one active.</param>
    /// <param name="targets">The drones and enemies at their start (<see cref="FightPlan.Targets"/>).</param>
    /// <param name="pickups">The arena's pickups (<see cref="ArenaLayout.Pickups"/>), all ready; null for none.</param>
    public static Fight Start(ShipParameters ship, IReadOnlyList<WeaponParameters> weapons, IReadOnlyList<ITarget> targets, PickupRules? pickups = null)
    {
        return new Fight(Ship.Start(ship), Armament.Loaded(weapons), targets, [], [], [], 0) { Pickups = PickupField.Start(pickups) };
    }

    /// <summary>
    /// Lost when the hull is gone, won when every target is broken (a fight without any is never won),
    /// otherwise null while the fight goes on. A loss counts first.
    /// </summary>
    public FightOutcome? Outcome
    {
        get
        {
            if (Ship.IsDestroyed)
            {
                return FightOutcome.Lost;
            }

            return Targets.Count > 0 && Targets.All(target => target.IsBroken) ? FightOutcome.Won : null;
        }
    }

    /// <summary>True during the tactical pause (Space): <see cref="Step"/> leaves the fight as it is, while the slot keys still work.</summary>
    public bool Paused { get; init; }

    /// <summary>True when the ship's beam burned in the last step and the fight goes on; the next step's beam cues follow it.</summary>
    public bool Beaming { get; init; }

    /// <summary>The arena's energy and repair pickups, ready or on their way back (<see cref="PickupField"/>).</summary>
    public IReadOnlyList<Pickup> Pickups { get; init; } = [];

    /// <summary>The damage the ship took so far, by source; each step adds its hits on the ship.</summary>
    public DamageTaken Damage { get; init; } = DamageTaken.None;

    /// <summary>
    /// The fight's numbers for the result screen: its time, the targets broken, the damage the ship took by source and,
    /// on a loss, the killing blow. The outcome is given, since leaving the arena (Fled) is not decided in here.
    /// </summary>
    public FightReport Report(FightOutcome outcome)
    {
        var killingBlow = outcome == FightOutcome.Lost ? Damage.KillingBlow : null;
        return new FightReport(outcome, Seconds, Targets.Count(target => target.IsBroken), Targets.Count, Damage.ByTotal, killingBlow);
    }

    /// <summary>Starts the tactical pause or ends it; a decided fight is not paused any more, since it waits only for the result screen.</summary>
    public Fight TogglePause()
    {
        if (!Paused && Outcome is not null)
        {
            return this;
        }

        return this with { Paused = !Paused };
    }

    /// <summary>Only this slot fires from now on (keys 1 to 4); a slot the ship does not have changes nothing.</summary>
    public Fight SelectSlot(int slot)
    {
        return this with { Armament = Armament.Select(slot) };
    }

    /// <summary>Adds the slot to the firing set or removes it (Alt with keys 1 to 4); the last one stays.</summary>
    public Fight ToggleSlot(int slot)
    {
        return this with { Armament = Armament.Toggle(slot) };
    }

    public FightStep Step(ShipInput flight, WeaponInput weapons, ShipParameters ship, ArenaLayout arena, double deltaSeconds)
    {
        if (Paused || Outcome is not null)
        {
            return FightStep.Still(this);
        }

        var seconds = Seconds + deltaSeconds;
        var flown = Ship.Step(flight, ship, arena, deltaSeconds);
        var targets = Targets.Select((target, index) => target.Moved(new Surroundings(flown.Motion, Targets, index, arena, seconds), deltaSeconds)).ToList();
        var bump = TargetCollisions.Bump(flown.Motion, ship.HullShape, targets, arena);

        // A bump may press the ship into an asteroid or the wall; they win, as they do in the ship's own step.
        var bumped = flown with { Motion = ArenaCollisions.Resolve(bump.Ship, ship.HullShape, arena) };
        var collected = PickupField.Collect(bumped, ship, Pickups, arena.Pickups, deltaSeconds);
        var strikes = Striking.Resolve(collected.Ship, ship.HullShape, bump.Targets, ship.Shield);
        var volley = Gunnery.Fire(strikes.Ship, Armament, strikes.Targets, weapons, ship.Energy.CombinedFireFactor, deltaSeconds);
        var burned = BeamStrike.Resolve(volley.Beams, strikes.Targets, arena);
        var shots = RoundFlight.Step([.. Rounds, .. volley.Rounds], burned.Targets, arena, deltaSeconds);
        var missiles = MissileFlight.Step([.. Missiles, .. volley.Missiles], shots.Targets, arena, deltaSeconds);
        var shipMove = volley.Ship.Motion.Position - Ship.Motion.Position;
        var hostile = HostileFire.Step(volley.Ship, shipMove, missiles.Targets, HostileRounds, ship, arena, deltaSeconds);
        IReadOnlyList<ShipHit> shipHits = [.. strikes.Hits, .. hostile.ShipHits];
        var decided = new Fight(hostile.Ship, volley.Armament, hostile.Targets, shots.Rounds, missiles.Missiles, hostile.Rounds, seconds) { Pickups = collected.Pickups, Damage = Damage.Add(shipHits) };
        // A decided fight steps no more, so a beam that burns in the deciding step stops with it.
        var fight = decided with { Beaming = burned.Beams.Count > 0 && decided.Outcome is null };
        var beam = FightCues.Beam(Beaming, fight.Beaming, fight.Ship.Motion.Position);
        var shipCues = FightCues.Ship(Ship, fight.Ship, fight.Outcome is not null);
        return new FightStep(fight, [.. burned.Hits, .. shots.Hits, .. missiles.Hits, .. hostile.Hits], burned.Beams, missiles.Blasts, shipHits)
        {
            Strikers = strikes.Strikers,
            Fired = [.. volley.Fired, .. hostile.Fired],
            Taken = collected.Taken,
            Cues = [.. beam, .. shipCues, .. FightCues.WindUps(Targets, fight.Targets), .. hostile.Bursts],
        };
    }
}
