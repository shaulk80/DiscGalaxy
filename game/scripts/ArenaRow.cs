using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>
/// The session screen's arenas (decision 0067): a button per arena, one of them pressed.
/// Pressing a button reports its arena's id. <see cref="Setup"/> comes before the row enters the tree.
/// </summary>
public partial class ArenaRow : PickRow
{
    /// <summary>The node name, so the loadout check can find the row.</summary>
    public const string NodeName = "ArenaRow";

    private const float ButtonWidth = 90;

    private IReadOnlyList<ArenaLayout> _arenas = [];

    /// <summary>The id of the arena whose button was pressed.</summary>
    public event Action<string>? ArenaPicked;

    /// <param name="arenaId">The arena picked so far, whose button starts pressed; the first when it is null or unknown.</param>
    public void Setup(IReadOnlyList<ArenaLayout> arenas, string? arenaId)
    {
        Name = NodeName;
        _arenas = arenas;
        Offer(ScreenTexts.ArenaHeading, [.. arenas.Select(arena => arena.Name)], Math.Max(0, IndexOf(arenaId)), ButtonWidth);
    }

    /// <summary>Presses the arena's button as the player would; false when there is no such arena.</summary>
    public bool Pick(string arenaId)
    {
        var index = IndexOf(arenaId);
        if (index < 0)
        {
            return false;
        }

        Press(index);
        return true;
    }

    protected override void OnPicked(int index)
    {
        ArenaPicked?.Invoke(_arenas[index].Id);
    }

    private int IndexOf(string? arenaId)
    {
        return _arenas.Select(arena => arena.Id).ToList().IndexOf(arenaId ?? string.Empty);
    }
}
