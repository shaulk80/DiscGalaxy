namespace DiscGalaxy.Core;

/// <summary>The fight after one step (<see cref="Fight.Step"/>) and the hits of that step.</summary>
public sealed record FightStep(Fight Fight, IReadOnlyList<ShotHit> Hits);
