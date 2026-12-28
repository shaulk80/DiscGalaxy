using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>What the session screen offers to fight and where, read once from the fight and arena data.</summary>
/// <param name="Groups">The fights by group, with what each brings; empty when the fight data did not load.</param>
/// <param name="StartingLineup">The enemies the custom fight starts a session with; null without a custom fight.</param>
/// <param name="RandomBudget">What a random fight spends, shown beside the custom fight's cost; null without a random fight.</param>
/// <param name="Arenas">The arenas any of the fights can be flown in; empty when the fight data did not load.</param>
public sealed record FightOffer(IReadOnlyList<FightGroupPreview> Groups, Lineup? StartingLineup, double? RandomBudget, IReadOnlyList<ArenaLayout> Arenas)
{
    public static FightOffer None { get; } = new([], null, null, []);

    /// <summary>The first fight listed; null when there is none.</summary>
    public FightPreview? First => Groups.SelectMany(group => group.Fights).FirstOrDefault();

    /// <summary>The fight with that id; null when it offers none.</summary>
    public FightPreview? Find(string? fightId)
    {
        return Groups.SelectMany(group => group.Fights).FirstOrDefault(preview => preview.Fight.Id == fightId);
    }
}
