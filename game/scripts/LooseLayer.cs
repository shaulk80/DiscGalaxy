using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the loose debris of the fight (<see cref="Fight.Loose"/>, decision 0069), a node per piece
/// (<see cref="LoosePieceNode"/>): each is drawn once and then only moved and turned.
/// </summary>
public partial class LooseLayer : Node2D
{
    private readonly List<LoosePieceNode> _nodes = [];

    /// <summary>Where the pieces are drawn, in the fight's order; read by the loose debris check.</summary>
    public IReadOnlyList<LoosePieceNode> Pieces => _nodes;

    /// <param name="pieces">The pieces as they are now; a fight keeps their number and order.</param>
    public void Show(IReadOnlyList<LoosePiece> pieces)
    {
        while (_nodes.Count < pieces.Count)
        {
            var node = new LoosePieceNode { Kind = pieces[_nodes.Count].Kind };
            _nodes.Add(node);
            AddChild(node);
        }

        for (var index = 0; index < pieces.Count; index++)
        {
            _nodes[index].Place(pieces[index]);
        }
    }

    /// <summary>Draws every piece again, for art values that changed.</summary>
    public void Redraw()
    {
        foreach (var node in _nodes)
        {
            node.QueueRedraw();
        }
    }
}
