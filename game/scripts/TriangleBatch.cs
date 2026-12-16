using System.Collections.Generic;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Triangles with a color at each corner, collected and then drawn in one draw call
/// (<see cref="RenderingServer.CanvasItemAddTriangleArray"/>), later ones over earlier ones. An effect made of many
/// small shapes, such as an explosion's puffs, embers and smoke ring, costs one call instead of one per shape; and
/// triangles need no triangulation, which a polygon with two corners in one spot fails (issue #47).
/// </summary>
public sealed class TriangleBatch
{
    /// <summary>Fewest and most edges a disc is drawn with; a larger disc gets more, so its rim stays round.</summary>
    private const int FewestEdges = 12;

    private const int MostEdges = 64;

    /// <summary>Pixels of rim per edge of a disc.</summary>
    private const float RimPerEdge = 4;

    private readonly List<Vector2> _points = [];

    private readonly List<Color> _colors = [];

    private readonly List<int> _indices = [];

    public bool IsEmpty => _indices.Count == 0;

    /// <summary>A quad from its four corners in order around it, each with its own color.</summary>
    public void AddQuad(Vector2 first, Vector2 second, Vector2 third, Vector2 fourth, Color firstColor, Color secondColor, Color thirdColor, Color fourthColor)
    {
        var start = _points.Count;
        _points.AddRange([first, second, third, fourth]);
        _colors.AddRange([firstColor, secondColor, thirdColor, fourthColor]);
        _indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
    }

    /// <summary>A filled disc of one color, as a fan of triangles around its center.</summary>
    public void AddDisc(Vector2 center, float radius, Color color)
    {
        var edges = Mathf.Clamp(Mathf.CeilToInt(Mathf.Tau * radius / RimPerEdge), FewestEdges, MostEdges);
        var middle = _points.Count;
        _points.Add(center);
        _colors.Add(color);
        for (var edge = 0; edge < edges; edge++)
        {
            _points.Add(center + (Vector2.Right.Rotated(Mathf.Tau * edge / edges) * radius));
            _colors.Add(color);
            _indices.AddRange([middle, middle + 1 + edge, middle + 1 + ((edge + 1) % edges)]);
        }
    }

    /// <summary>Draws everything added on the canvas in one call and empties the batch; nothing when it is empty.</summary>
    public void Draw(CanvasItem canvas)
    {
        if (IsEmpty)
        {
            return;
        }

        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(), [.. _indices], [.. _points], [.. _colors]);
        _points.Clear();
        _colors.Clear();
        _indices.Clear();
    }
}
