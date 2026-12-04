namespace DiscGalaxy.Core;

/// <summary>The fight after one step (<see cref="Fight.Step"/>), the hits of that step, and the beams that burned in it.</summary>
/// <param name="Beams">Each beam from the ship to where it stopped; empty when no beam fired.</param>
public sealed record FightStep(Fight Fight, IReadOnlyList<ShotHit> Hits, IReadOnlyList<Segment> Beams);
