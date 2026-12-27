using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the style's backdrop around the camera, behind the grid, dust and arena (<see cref="StylePainter.DrawBackdrop"/>);
/// for a style without one it draws nothing and never redraws. The sky is too far away for the zoom to change it, so it
/// keeps its size on the screen (decision 0066).
/// </summary>
public partial class BackdropLayer : Node2D
{
    private readonly StylePainter _painter = StylePainters.Current;

    public override void _Ready()
    {
        // A backdrop texture is drawn over the whole view and repeats.
        TextureRepeat = TextureRepeatEnum.Enabled;
    }

    public override void _Process(double delta)
    {
        if (_painter.HasBackdrop)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var camera = GetViewport().GetCamera2D();
        if (!_painter.HasBackdrop || camera is null)
        {
            return;
        }

        var center = camera.GetScreenCenterPosition();
        var unzoomed = 1 / camera.Zoom.X;
        DrawSetTransform(center * (1 - unzoomed), 0, Vector2.One * unzoomed);
        _painter.DrawBackdrop(this, center, GetViewportRect().Size.Length() / 2);
    }
}
