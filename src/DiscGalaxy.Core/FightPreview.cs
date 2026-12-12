namespace DiscGalaxy.Core;

/// <summary>A fight as the session screen lists it: the fight and the targets it brings.</summary>
public sealed record FightPreview(FightPlan Fight, IReadOnlyList<RosterLine> Roster);
