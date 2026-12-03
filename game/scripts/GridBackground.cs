using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Placeholder backdrop: a fixed grid that shows where the ship is in the arena. The two axis lines mark the
/// center. Motion between grid lines is shown by the dust (<see cref="DustLayer"/>).
/// </summary>
public partial class GridBackground : Node2D
{
    private const int HalfExtent = 5000;

    private const int Spacing = 200;

    private StylePainter _painter = StylePainters.For(ViewOptions.Default.Style);

    public StylePainter Painter
    {
        get => _painter;
        set
        {
            _painter = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        for (var offset = -HalfExtent; offset <= HalfExtent; offset += Spacing)
        {
            var isAxis = offset == 0;
            _painter.DrawGridLine(this, new Vector2(offset, -HalfExtent), new Vector2(offset, HalfExtent), isAxis);
            _painter.DrawGridLine(this, new Vector2(-HalfExtent, offset), new Vector2(HalfExtent, offset), isAxis);
        }
    }
}
