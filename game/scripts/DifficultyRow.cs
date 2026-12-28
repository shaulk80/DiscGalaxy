using System;
using System.Linq;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>
/// The session screen's difficulty: a button per level, one of them pressed. Pressing a
/// button reports its level. <see cref="Setup"/> comes before the row enters the tree.
/// </summary>
public partial class DifficultyRow : PickRow
{
    /// <summary>The node name, so the loadout check can find the row.</summary>
    public const string NodeName = "DifficultyRow";

    private const float ButtonWidth = 90;

    private static readonly Difficulty[] Levels = Enum.GetValues<Difficulty>();

    /// <summary>The level whose button was pressed.</summary>
    public event Action<Difficulty>? DifficultyPicked;

    /// <param name="difficulty">The level picked so far; its button starts pressed.</param>
    public void Setup(Difficulty difficulty)
    {
        Name = NodeName;
        Offer(ScreenTexts.DifficultyHeading, [.. Levels.Select(ScreenTexts.DifficultyName)], Array.IndexOf(Levels, difficulty), ButtonWidth);
    }

    /// <summary>Presses the level's button as the player would.</summary>
    public void Pick(Difficulty difficulty)
    {
        Press(Array.IndexOf(Levels, difficulty));
    }

    protected override void OnPicked(int index)
    {
        DifficultyPicked?.Invoke(Levels[index]);
    }
}
