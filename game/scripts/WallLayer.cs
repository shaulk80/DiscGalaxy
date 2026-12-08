using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the arena wall around the arena's center (<see cref="StylePainter.DrawWall"/>), every frame, since it
/// ripples and brightens near the ship. The camera sits on the ship (its lead is only an offset), so the camera's own
/// place is the ship's. Pausing the arena holds the ripples still.
/// </summary>
public partial class WallLayer : Node2D
{
    private readonly StylePainter _painter = StylePainters.Current;

    private float _radius;

    /// <summary>Pixels of the wall from the arena's center; 0 draws nothing.</summary>
    public float Radius
    {
        get => _radius;
        set
        {
            _radius = value;
            QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        if (_radius > 0)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var camera = GetViewport().GetCamera2D();
        if (_radius <= 0 || camera is null)
        {
            return;
        }

        var halfSize = GetViewportRect().Size.Length() / 2 / camera.Zoom.X;
        _painter.DrawWall(this, new WallView(_radius, camera.GetScreenCenterPosition(), halfSize, camera.GlobalPosition));
    }
}
