namespace DiscGalaxy.Core;

/// <summary>One group of the session screen's fight list, with its fights in the order of fights.json.</summary>
public sealed record FightGroupPreview(FightGroup Group, IReadOnlyList<FightPreview> Fights);
