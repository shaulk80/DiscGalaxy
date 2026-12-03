using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Speed cue everywhere in the arena: two layers of dust specks around the camera. Near specks are fixed in
/// the world; far specks move at a fraction of the ship's speed, which reads as depth. Optionally both get a trail
/// that grows with speed (off by default: the owner found trails hard on the eyes, decision 0003).
/// </summary>
public partial class DustLayer : Node2D
{
    /// <summary>How far a far speck appears to move compared to a near one.</summary>
    private const float FarParallax = 0.4f;

    /// <summary>Seconds of relative motion a trail shows.</summary>
    private const float TrailSeconds = 0.06f;

    private static readonly DustLayout NearLayout = new(CellSize: 180, PointsPerCell: 2, Seed: 11);

    private static readonly DustLayout FarLayout = new(CellSize: 120, PointsPerCell: 2, Seed: 23);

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

    public bool ShowTrails { get; set; } = ViewOptions.Default.DustTrails;

    /// <summary>The ship whose velocity sets the trails; without one the dust has no trails.</summary>
    public ShipNode? Ship { get; set; }

    public override void _Process(double delta)
    {
        QueueRedraw();
    }

    public override void _Draw()
    {
        var camera = GetViewport().GetCamera2D();
        if (camera is null)
        {
            return;
        }

        var center = camera.GetScreenCenterPosition();
        var halfSize = GetViewportRect().Size.Length() / 2 / camera.Zoom.X;
        var velocity = ShowTrails ? Ship?.WorldVelocity ?? Vector2.Zero : Vector2.Zero;
        DrawLayer(center * FarParallax, center * (1 - FarParallax), halfSize, velocity * FarParallax, FarLayout, false);
        DrawLayer(center, Vector2.Zero, halfSize, velocity, NearLayout, true);
    }

    private void DrawLayer(Vector2 fieldCenter, Vector2 shift, float halfSize, Vector2 velocity, DustLayout layout, bool near)
    {
        var trail = velocity * TrailSeconds;
        foreach (var point in DustField.PointsAround(new Vec2(fieldCenter.X, fieldCenter.Y), halfSize, layout))
        {
            _painter.DrawSpeck(this, new Vector2((float)point.X, (float)point.Y) + shift, trail, near);
        }
    }
}
