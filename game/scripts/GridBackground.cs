using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Placeholder backdrop: a fixed grid so that motion and turning of the ship are visible
/// (the camera follows the ship, so an empty screen shows no movement).
/// </summary>
public partial class GridBackground : Node2D
{
    private const int HalfExtent = 5000;

    private const int Spacing = 200;

    private static readonly Color LineColor = new(0.25f, 0.3f, 0.4f);

    private static readonly Color AxisColor = new(0.5f, 0.55f, 0.7f);

    public override void _Draw()
    {
        for (var offset = -HalfExtent; offset <= HalfExtent; offset += Spacing)
        {
            var color = offset == 0 ? AxisColor : LineColor;
            DrawLine(new Vector2(offset, -HalfExtent), new Vector2(offset, HalfExtent), color);
            DrawLine(new Vector2(-HalfExtent, offset), new Vector2(HalfExtent, offset), color);
        }
    }
}
