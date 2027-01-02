namespace DiscGalaxy.Core;

/// <summary>
/// Everything that changes during a fight: the player's ship, its weapon slots and the set that fires, the targets
/// (practice drones and turrets, enemy ships), the rounds and missiles in flight (the hostile rounds apart), and the
/// time since the start. <see cref="Step"/> flies the ship (an impact on the planet hurts it, <see cref="PlanetLanding"/>), moves the targets (drones along their patrols, enemies
/// as their behavior steers them; enemies pass through each other, decision 0025; the planet pulls and hurts them too, decision 0071), lets a ramming ship hit the
/// targets it meets (<see cref="Ramming"/>), bumps ship and targets, flies the loose debris and lets them bump it (<see cref="LooseDebris"/>, whose pieces the step's hits, blasts and thrown branches push at its end), burns the ship and the targets in the star's heat (<see cref="Burning"/>), takes the pickups the ship touches, lets the targets' strikes hit the ship, fires, applies the beams' hits, moves the rounds
/// and the missiles and applies theirs (all of them may shoot the targets' missiles and mines too, <see cref="MissileScreen"/>; a target's spinning branch sends rounds back and stops the rest, <see cref="BranchScreen"/>), flies the ship's shells or detonates them (<see cref="ShellFlight"/>), sets off the mines a target came near or whose time ran out (<see cref="MineField"/>), lets the targets' guns fire and their rounds hit (or, while Reflect runs, fly
/// back as the ship's own, decision 0035), their mortars' shells burst (<see cref="MortarFire"/>), their missiles home on the ship (<see cref="HostileMissileFlight"/>), their mines creep to it (<see cref="HostileMineField"/>) and their thrown branches fly out and back (<see cref="HostileBranchFlight"/>), then charges the ship in the exit portal. Once the fight has an <see cref="Outcome"/>, nothing moves any more, nor during the tactical
/// pause (<see cref="Paused"/>), which only lets the active weapons change.
/// </summary>
/// <param name="Targets">The drones and enemies, in the order the fight plan lists them (<see cref="FightPlan.Targets"/>).</param>
/// <param name="HostileRounds">The targets' rounds in flight, and the ship's own that a branch sent back; they hurt only the player's ship.</param>
/// <param name="Seconds">Time since the fight started; the drones' patrols follow it.</param>
public sealed record Fight(Ship Ship, Armament Armament, IReadOnlyList<ITarget> Targets, IReadOnlyList<Round> Rounds, IReadOnlyList<Missile> Missiles, IReadOnlyList<Round> HostileRounds, double Seconds)
{
    /// <param name="weapons">The weapons in the ship's slots, in slot order (<see cref="WeaponCatalog.Arm"/>); all start loaded, the first one active.</param>
    /// <param name="targets">The drones and enemies at their start (<see cref="FightPlan.Targets"/>).</param>
    /// <param name="pickups">The arena's pickups (<see cref="ArenaLayout.Pickups"/>), all ready; null for none.</param>
    /// <param name="portal">The arena's exit portal (<see cref="ArenaLayout.Portal"/>), closed; null for none.</param>
    /// <param name="loose">The arena's loose debris (<see cref="ArenaLayout.LoosePieces"/>), at rest; null for none.</param>
    /// <param name="shipStart">Where the ship starts (<see cref="ArenaLayout.ShipStart"/>); left out, the arena center.</param>
    public static Fight Start(ShipParameters ship, IReadOnlyList<WeaponParameters> weapons, IReadOnlyList<ITarget> targets, PickupRules? pickups = null, PortalRules? portal = null, IReadOnlyList<LoosePiece>? loose = null, Vec2 shipStart = default)
    {
        return new Fight(Ship.Start(ship, shipStart), Armament.Loaded(weapons, ship.Hardpoints), targets, [], [], [], 0) { Pickups = PickupField.Start(pickups), Portal = PortalGate.Start(portal), Loose = loose ?? [] };
    }

    /// <summary>
    /// Lost when the hull is gone, given up when the player gave it up (<see cref="GiveUp"/>), won when every target is
    /// broken (a fight without any is never won), fled when the ship left through the exit portal, otherwise null
    /// while the fight goes on. They count in that order.
    /// </summary>
    public FightOutcome? Outcome
    {
        get
        {
            if (Ship.IsDestroyed)
            {
                return FightOutcome.Lost;
            }

            if (GaveUp)
            {
                return FightOutcome.GaveUp;
            }

            if (IsCleared(Targets))
            {
                return FightOutcome.Won;
            }

            return Portal is { Jumped: true } ? FightOutcome.Fled : null;
        }
    }

    /// <summary>True once the player gave the fight up (<see cref="GiveUp"/>).</summary>
    public bool GaveUp { get; init; }

    /// <summary>The arena's exit portal, closed or open, with the ship's charge in it; null in an arena without one.</summary>
    public Portal? Portal { get; init; }

    /// <summary>True during the tactical pause (Space): <see cref="Step"/> leaves the fight as it is, while the slot keys still work.</summary>
    public bool Paused { get; init; }

    /// <summary>
    /// The loops of the ship's held beams that burned in the last step (<see cref="BeamShot.Loop"/>), each once, while
    /// the fight goes on; the next step's beam cues follow them.
    /// </summary>
    public IReadOnlyList<string> BeamLoops { get; init; } = [];

    /// <summary>True when the ship was in the heat of the arena's star after the last step, while the fight goes on; the next step's heat cues follow it.</summary>
    public bool InHeat { get; init; }

    /// <summary>The ship's mines out, in the order they were laid (<see cref="MineField"/>, decision 0038).</summary>
    public IReadOnlyList<Mine> Mines { get; init; } = [];

    /// <summary>The ship's shells in flight (<see cref="ShellFlight"/>, decision 0040).</summary>
    public IReadOnlyList<Shell> Shells { get; init; } = [];

    /// <summary>The targets' mortar shells on their way to their marked spots (<see cref="MortarFire"/>, decision 0046).</summary>
    public IReadOnlyList<MortarShell> HostileShells { get; init; } = [];

    /// <summary>The targets' missiles in flight, homing on the ship (<see cref="HostileMissileFlight"/>, decision 0047); they are not among <see cref="Targets"/>.</summary>
    public IReadOnlyList<HostileMissile> HostileMissiles { get; init; } = [];

    /// <summary>The targets' mines out, in the order they were laid (<see cref="HostileMineField"/>, decision 0056); they are not among <see cref="Targets"/>.</summary>
    public IReadOnlyList<HostileMine> HostileMines { get; init; } = [];

    /// <summary>The targets' spinning branches thrown and not yet back (<see cref="HostileBranchFlight"/>, decision 0058).</summary>
    public IReadOnlyList<HostileBranch> HostileBranches { get; init; } = [];

    /// <summary>The arena's energy and repair pickups, ready or on their way back (<see cref="PickupField"/>).</summary>
    public IReadOnlyList<Pickup> Pickups { get; init; } = [];

    /// <summary>The loose debris, where it is now (<see cref="LooseDebris"/>, decision 0069); every piece keeps its index.</summary>
    public IReadOnlyList<LoosePiece> Loose { get; init; } = [];

    /// <summary>The damage the ship took so far, by source; each step adds its hits on the ship.</summary>
    public DamageTaken Damage { get; init; } = DamageTaken.None;

    /// <summary>
    /// The fight's numbers for the result screen: how it ended, its time, the targets broken, the damage the ship took
    /// by source and, when the hull is gone, the killing blow. Null while the fight has no <see cref="Outcome"/>.
    /// </summary>
    public FightReport? Report()
    {
        if (Outcome is not { } outcome)
        {
            return null;
        }

        var killingBlow = outcome == FightOutcome.Lost ? Damage.KillingBlow : null;
        return new FightReport(outcome, Seconds, Targets.Count(target => target.IsBroken), Targets.Count, Damage.ByTotal, killingBlow);
    }

    /// <summary>Ends the fight as given up, a loss the player chose (Esc and a confirmation); a decided fight stays as it is.</summary>
    public Fight GiveUp()
    {
        if (Outcome is not null)
        {
            return this;
        }

        return this with { GaveUp = true, Paused = false };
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
        var field = arena with { Adrift = Loose };
        var landed = PlanetLanding.Resolve(Ship.Flown(flight, ship, field, deltaSeconds, weapons.Aim), ship, field);
        var flown = landed.Ship;
        var around = new Surroundings(flown.Motion, Targets, 0, field, seconds) { Missiles = Missiles, Mines = Mines, HostileMines = HostileMines, HostileBranches = HostileBranches, ShieldSeconds = flown.Shield.UpSeconds };
        var flights = Targets.Select((target, index) => target.Flown(around with { Self = index }, deltaSeconds)).ToList();
        var ram = Ramming.Resolve(flown, ship, [.. flights.Select(flight => flight.Target)]);
        var bump = TargetCollisions.Bump(ram.Ship.Motion, ship.HullShape, ram.Targets, arena);
        var swept = LooseDebris.Step(bump.Ship, ship, bump.Targets, field, deltaSeconds);
        var cover = arena with { Adrift = swept.Pieces };

        // A bump may press the ship into an obstacle or the wall; they win, as they do in the ship's own step.
        var bumped = PlanetLanding.Resolve(ram.Ship with { Motion = swept.Ship }, ship, arena);
        var heated = Burning.Resolve(bumped.Ship, ship, swept.Targets, arena, Seconds, seconds);
        var collected = PickupField.Collect(heated.Ship, ship, Pickups, arena.Pickups, deltaSeconds);
        var strikes = Striking.Resolve(collected.Ship, ship.HullShape, heated.Targets, ship.Shield, cover, seconds);
        var volley = Gunnery.Fire(strikes.Ship, Armament, strikes.Targets, weapons, strikes.Ship.CombinedFireFactor(ship), deltaSeconds, Mines, Shells);
        var screens = BranchScreen.Of(strikes.Targets, HostileBranches);
        var burned = BeamStrike.Resolve(volley.Beams, MissileScreen.Behind(strikes.Targets, HostileMissiles, HostileMines), cover, screens);
        var shots = RoundFlight.Step([.. Rounds, .. volley.Rounds], burned.Targets, cover, deltaSeconds, screens);
        var missiles = MissileFlight.Step([.. Missiles, .. volley.Missiles], shots.Targets, cover, deltaSeconds, screens);
        var shells = ShellFlight.Step([.. Shells, .. volley.Shells], missiles.Targets, cover, volley.Detonated, deltaSeconds, screens);
        var mines = MineField.Step([.. Mines, .. volley.Mines], shells.Targets, deltaSeconds, screens);
        var screened = MissileScreen.Split(mines.Targets, Targets.Count);
        var shipMove = volley.Ship.Motion.Position - Ship.Motion.Position;
        var hostile = HostileFire.Step(volley.Ship, shipMove, screened.Targets, HostileRounds, ship, cover, deltaSeconds);
        var mortars = MortarFire.Step(hostile.Ship, [.. HostileShells, .. hostile.Lobbed], ship, deltaSeconds);
        var homing = HostileMissileFlight.Step(mortars.Ship, shipMove, [.. screened.Missiles, .. hostile.Launched], hostile.Targets, ship, cover, deltaSeconds);
        var creeping = HostileMineField.Step(homing.Ship, [.. screened.Mines, .. hostile.Laid], ship, cover, deltaSeconds);
        var branches = HostileBranchFlight.Step(creeping.Ship, [.. HostileBranches, .. hostile.Thrown], hostile.Targets, ship, cover, deltaSeconds);
        IReadOnlyList<ShipHit> shipHits = [.. new[] { landed.Hit, bumped.Hit, heated.Hit }.OfType<ShipHit>(), .. strikes.Hits, .. hostile.ShipHits, .. mortars.ShipHits, .. homing.ShipHits, .. creeping.ShipHits, .. branches.ShipHits];
        var portal = StepPortal(branches.Ship, hostile.Targets, shipHits.Count > 0, arena.Portal, deltaSeconds);
        IReadOnlyList<ShotHit> hits = [.. burned.Hits, .. shots.Hits, .. missiles.Hits, .. shells.Hits, .. mines.Hits];
        IReadOnlyList<Blast> blasts = [.. missiles.Blasts, .. shells.Blasts, .. mines.Blasts, .. mortars.Blasts, .. homing.Blasts, .. creeping.Blasts];
        var decided = new Fight(branches.Ship, volley.Armament, hostile.Targets, [.. shots.Rounds, .. hostile.Reflected], [.. missiles.Missiles, .. homing.Reflected], [.. hostile.Rounds, .. shots.Mirrored], seconds)
        {
            Mines = mines.Mines,
            Shells = shells.Shells,
            HostileShells = mortars.Shells,
            HostileMissiles = homing.Missiles,
            HostileMines = creeping.Mines,
            HostileBranches = branches.Branches,
            Pickups = collected.Pickups,
            Damage = Damage.Add(shipHits),
            Portal = portal?.Portal,
            Loose = LooseDebris.Swept(LooseDebris.Struck(swept.Pieces, arena.Loose, [.. hits, .. hostile.Hits], blasts), branches.Sweeps, arena),
        };
        // A decided fight steps no more, so a beam that burns in the deciding step stops with it, and so does the heat.
        var goesOn = decided.Outcome is null;
        IReadOnlyList<string> loops = goesOn ? [.. volley.Beams.Select(shot => shot.Loop).OfType<string>().Distinct()] : [];
        var fight = decided with { BeamLoops = loops, InHeat = goesOn && arena.Star?.DamageAt(decided.Ship.Motion.Position) > 0 };
        var beam = FightCues.Beam(BeamLoops, fight.BeamLoops, fight.Ship.Motion.Position);
        var heat = FightCues.Heat(InHeat, fight.InHeat, fight.Ship.Motion.Position);
        var shipCues = FightCues.Ship(Ship, fight.Ship, fight.Outcome is not null, ship.Signature?.Kind);
        return new FightStep(fight, [.. hits.Select(hit => MissileScreen.Hit(hit, mines.Targets, Targets.Count)), .. hostile.Hits, .. branches.Bounces], burned.Beams, blasts, shipHits)
        {
            Strikers = strikes.Strikers,
            Rams = ram.Hits,
            Crashes = Crashes(flights),
            Burns = heated.Burns,
            Reflections = [.. hostile.Reflections, .. homing.Reflections, .. branches.Reflections],
            ShotDown = screened.ShotDown,
            Fired = [.. volley.Fired, .. hostile.Fired],
            Taken = collected.Taken,
            Cues = [.. beam, .. heat, .. shipCues, .. FightCues.WindUps(Targets, fight.Targets), .. hostile.Bursts, .. FightCues.MendLinks(Targets, fight.Targets), .. FightCues.Cloaks(Targets, fight.Targets), .. FightCues.Teleports(Targets, fight.Targets), .. portal?.Cues ?? []],
        };
    }

    /// <summary>True when the fight brought targets and every one is broken.</summary>
    private static bool IsCleared(IReadOnlyList<ITarget> targets)
    {
        return targets.Count > 0 && targets.All(target => target.IsBroken);
    }

    /// <summary>The impacts on the planet of the targets' own flight in the step.</summary>
    private static IReadOnlyList<BodyHit> Crashes(IReadOnlyList<TargetFlight> flights)
    {
        return [.. flights.Index()
            .Where(entry => entry.Item.Impact is not null)
            .Select(entry => new BodyHit(entry.Item.Impact!.Value.Position, entry.Index, entry.Item.Impact.Value.Shielded, entry.Item.Target.IsBroken, entry.Item.Impact.Value.Damage))];
    }

    /// <summary>Counts the portal down and charges the ship in it; null in an arena without one.</summary>
    /// <param name="ship">The ship at the end of the step.</param>
    /// <param name="targets">The targets at the end of the step: when all are broken, the fight is won and the ship stays.</param>
    /// <param name="hit">True when something hit the ship in the step.</param>
    private PortalStep? StepPortal(Ship ship, IReadOnlyList<ITarget> targets, bool hit, PortalRules? rules, double deltaSeconds)
    {
        if (Portal is not { } portal)
        {
            return null;
        }

        var decided = ship.IsDestroyed || IsCleared(targets);
        return PortalGate.Step(portal, ship.Motion.Position, hit, rules?.HitResetsCharge ?? false, decided, deltaSeconds);
    }
}
