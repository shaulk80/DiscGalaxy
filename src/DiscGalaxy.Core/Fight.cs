namespace DiscGalaxy.Core;

/// <summary>
/// Everything that changes during a fight: the player's ship, its weapon slots, the practice drones, the rounds and
/// missiles in flight, and the time since the start. <see cref="Step"/> flies the ship, moves the drones along
/// their patrols, bumps ship and drones apart, fires, applies the beams' hits, then moves the rounds and the
/// missiles and applies theirs.
/// </summary>
/// <param name="Seconds">Time since the fight started; the drones' patrols follow it.</param>
public sealed record Fight(Ship Ship, IReadOnlyList<WeaponSlot> Slots, IReadOnlyList<Drone> Drones, IReadOnlyList<Round> Rounds, IReadOnlyList<Missile> Missiles, double Seconds)
{
    /// <param name="weapons">The weapons in the ship's slots, in slot order (<see cref="WeaponCatalog.Arm"/>); all start loaded.</param>
    public static Fight Start(ShipParameters ship, IReadOnlyList<WeaponParameters> weapons, ArenaLayout arena)
    {
        var slots = weapons.Select(weapon => new WeaponSlot(weapon, 0)).ToList();
        var drones = arena.Drones.Select(Drone.Start).ToList();
        return new Fight(Ship.Start(ship), slots, drones, [], [], 0);
    }

    public FightStep Step(ShipInput flight, WeaponInput weapons, ShipParameters ship, ArenaLayout arena, double deltaSeconds)
    {
        var seconds = Seconds + deltaSeconds;
        var flown = Ship.Step(flight, ship, arena, deltaSeconds);
        var drones = Drones.Select(drone => Moved(drone, arena, seconds, deltaSeconds)).ToList();
        var bump = DroneCollisions.Bump(flown.Motion, ship.HullShape, drones, arena, seconds);

        // A bump may press the ship into an asteroid or the wall; they win, as they do in the ship's own step.
        var bumped = flown with { Motion = ArenaCollisions.Resolve(bump.Ship, ship.HullShape, arena) };
        var volley = Gunnery.Fire(bumped, Slots, bump.Drones, weapons, deltaSeconds);
        var burned = BeamStrike.Resolve(volley.Beams, bump.Drones, arena);
        var shots = RoundFlight.Step([.. Rounds, .. volley.Rounds], burned.Drones, arena, deltaSeconds);
        var missiles = MissileFlight.Step([.. Missiles, .. volley.Missiles], shots.Drones, arena, deltaSeconds);
        var fight = new Fight(volley.Ship, volley.Slots, missiles.Drones, shots.Rounds, missiles.Missiles, seconds);
        return new FightStep(fight, [.. burned.Hits, .. shots.Hits, .. missiles.Hits], burned.Beams, missiles.Blasts);
    }

    private static Drone Moved(Drone drone, ArenaLayout arena, double seconds, double deltaSeconds)
    {
        var recovered = drone.Recovered(arena.DroneKnock.Recovery, deltaSeconds).At(seconds);
        return DroneCollisions.KeepClear(recovered, arena);
    }
}
