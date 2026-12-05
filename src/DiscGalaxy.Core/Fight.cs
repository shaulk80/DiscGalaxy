namespace DiscGalaxy.Core;

/// <summary>
/// Everything that changes during a fight: the player's ship, its weapon slots and the set that fires, the practice
/// drones and turrets, the rounds and missiles in flight (the turrets' rounds apart), and the time since the start.
/// <see cref="Step"/> flies the ship, moves the drones along their patrols, bumps ship and drones apart, fires,
/// applies the beams' hits, moves the rounds and the missiles and applies theirs, then lets the turrets fire and
/// their rounds hit. Once the fight has an <see cref="Outcome"/>, nothing moves any more, nor during the tactical
/// pause (<see cref="Paused"/>), which only lets the active weapons change.
/// </summary>
/// <param name="HostileRounds">The turrets' rounds in flight; they hurt only the player's ship.</param>
/// <param name="Seconds">Time since the fight started; the drones' patrols follow it.</param>
public sealed record Fight(Ship Ship, Armament Armament, IReadOnlyList<Drone> Drones, IReadOnlyList<Round> Rounds, IReadOnlyList<Missile> Missiles, IReadOnlyList<Round> HostileRounds, double Seconds)
{
    /// <param name="weapons">The weapons in the ship's slots, in slot order (<see cref="WeaponCatalog.Arm"/>); all start loaded, the first one active.</param>
    public static Fight Start(ShipParameters ship, IReadOnlyList<WeaponParameters> weapons, ArenaLayout arena)
    {
        var drones = arena.Drones.Select(Drone.Start).ToList();
        return new Fight(Ship.Start(ship), Armament.Loaded(weapons), drones, [], [], [], 0);
    }

    /// <summary>
    /// Lost when the hull is gone, won when every drone and turret is broken (a fight without any is never won),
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

            return Drones.Count > 0 && Drones.All(drone => drone.IsBroken) ? FightOutcome.Won : null;
        }
    }

    /// <summary>True during the tactical pause (Space): <see cref="Step"/> leaves the fight as it is, while the slot keys still work.</summary>
    public bool Paused { get; init; }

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
        var drones = Drones.Select(drone => Moved(drone, arena, seconds, deltaSeconds)).ToList();
        var bump = DroneCollisions.Bump(flown.Motion, ship.HullShape, drones, arena, seconds);

        // A bump may press the ship into an asteroid or the wall; they win, as they do in the ship's own step.
        var bumped = flown with { Motion = ArenaCollisions.Resolve(bump.Ship, ship.HullShape, arena) };
        var volley = Gunnery.Fire(bumped, Armament, bump.Drones, weapons, ship.Energy.CombinedFireFactor, deltaSeconds);
        var burned = BeamStrike.Resolve(volley.Beams, bump.Drones, arena);
        var shots = RoundFlight.Step([.. Rounds, .. volley.Rounds], burned.Drones, arena, deltaSeconds);
        var missiles = MissileFlight.Step([.. Missiles, .. volley.Missiles], shots.Drones, arena, deltaSeconds);
        var shipMove = volley.Ship.Motion.Position - Ship.Motion.Position;
        var hostile = HostileFire.Step(volley.Ship, shipMove, missiles.Drones, HostileRounds, ship, arena, deltaSeconds);
        var fight = new Fight(hostile.Ship, volley.Armament, hostile.Drones, shots.Rounds, missiles.Missiles, hostile.Rounds, seconds);
        return new FightStep(fight, [.. burned.Hits, .. shots.Hits, .. missiles.Hits, .. hostile.Hits], burned.Beams, missiles.Blasts, hostile.ShipHits);
    }

    private static Drone Moved(Drone drone, ArenaLayout arena, double seconds, double deltaSeconds)
    {
        var recovered = drone.Recovered(arena.DroneKnock.Recovery, deltaSeconds).At(seconds);
        return DroneCollisions.KeepClear(recovered, arena);
    }
}
