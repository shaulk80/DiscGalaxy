namespace DiscGalaxy.Core;

/// <summary>
/// A kind of enemy in the "kinds" list of a fight with drawn starts (<see cref="RandomKind"/>, <see cref="CustomKind"/>);
/// <see cref="DrawnKinds"/> checks such a list.
/// </summary>
public interface IDrawnKind
{
    /// <summary>The id of its kind in game/data/enemies.</summary>
    string Enemy { get; }

    /// <summary>At most how many of them one fight brings.</summary>
    int Most { get; }
}
