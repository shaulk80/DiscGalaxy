using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>One loose piece of debris (<see cref="LooseLayer"/>), drawn at its kind's own size; the node places, turns and scales it.</summary>
public partial class LoosePieceNode : Node2D
{
    /// <summary>What it is, for its outline and its sprite.</summary>
    public required DebrisKind Kind { get; init; }

    public void Place(LoosePiece piece)
    {
        Position = piece.Position.ToGodot();
        Rotation = (float)piece.Heading;
        Scale = Vector2.One * (float)piece.Scale;
    }

    public override void _Draw()
    {
        StylePainters.Current.DrawDebris(this, Kind);
    }
}
