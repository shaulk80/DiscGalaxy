namespace DiscGalaxy.Core;

/// <summary>
/// The fight after one step (<see cref="Fight.Step"/>), the hits of that step, the beams that burned in it, the
/// missiles that exploded and the strikes and hostile rounds that hit the player's ship.
/// </summary>
/// <param name="Beams">Each beam from the ship to where it stopped or its range ended; empty when no beam fired.</param>
/// <param name="Blasts">The missiles and then the shells that exploded in the step, then the mines that blew up, then the hostile mortars' shells that burst, the hostile missiles that exploded and the hostile mines that blew up.</param>
/// <param name="ShipHits">The strikes, the hostile rounds, the mortar bursts, the hostile missiles' and the hostile mines' blasts and the thrown branches that hit the ship in the step.</param>
public sealed record FightStep(Fight Fight, IReadOnlyList<ShotHit> Hits, IReadOnlyList<BeamTrace> Beams, IReadOnlyList<Blast> Blasts, IReadOnlyList<ShipHit> ShipHits)
{
    /// <summary>The indexes of the targets that struck the ship in the step (<see cref="ITarget.Strike"/>), in <see cref="Fight.Targets"/>.</summary>
    public IReadOnlyList<int> Strikers { get; init; } = [];

    /// <summary>The targets the ramming ship met in the step (<see cref="Ramming"/>).</summary>
    public IReadOnlyList<BodyHit> Rams { get; init; } = [];

    /// <summary>The targets that flew, or were pushed, into the planet in the step, hard enough to be hurt (<see cref="ITarget.Flown"/>).</summary>
    public IReadOnlyList<BodyHit> Crashes { get; init; } = [];

    /// <summary>The targets that a pulse of the star's heat reached in the step (<see cref="Burning"/>).</summary>
    public IReadOnlyList<BodyHit> Burns { get; init; } = [];

    /// <summary>The hostile rounds, then the hostile missiles, the ship's reflecting shield sent back in the step (<see cref="HostileFire"/>, decision 0035; <see cref="HostileMissileFlight"/>, decision 0047).</summary>
    public IReadOnlyList<RoundReflected> Reflections { get; init; } = [];

    /// <summary>The hostile missiles and mines the ship's weapons shot in the step (<see cref="MissileScreen"/>); they do no damage.</summary>
    public IReadOnlyList<IHostileOrdnance> ShotDown { get; init; } = [];

    /// <summary>The rounds, missiles and shells fired and the mines laid in the step, the player's first, then the targets'.</summary>
    public IReadOnlyList<FiredShot> Fired { get; init; } = [];

    /// <summary>The pickups the ship took in the step.</summary>
    public IReadOnlyList<PickupTaken> Taken { get; init; } = [];

    /// <summary>
    /// What the step started or ended, for the sounds: the beam's start and stop, then the star's heat around the ship, then the ship's own (afterburner start and
    /// stop, shield up, dash), then the targets' wind-ups, then their bursts, then the menders' links that came on, then the targets' cloaks that came on or went off, then their teleports' marks and jumps.
    /// </summary>
    public IReadOnlyList<FightCue> Cues { get; init; } = [];

    /// <summary>The fight as it is, with nothing fired or hit; for showing it before the first step.</summary>
    public static FightStep Still(Fight fight)
    {
        return new FightStep(fight, [], [], [], []);
    }
}
