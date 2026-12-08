using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Speed cue everywhere in the arena: two layers of dust specks around the camera. Near specks are fixed in
/// the world; far specks move at a fraction of the ship's speed, which reads as depth. No speed trails: the
/// owner found them hard on the eyes (decision 0003).
/// </summary>
public partial class DustLayer : Node2D
{
    /// <summary>How far a far speck appears to move compared to a near one.</summary>
    private const float FarParallax = 0.4f;

    private static readonly DustLayout NearLayout = new(CellSize: 180, PointsPerCell: 2, Seed: 11);

    private static readonly DustLayout FarLayout = new(CellSize: 120, PointsPerCell: 2, Seed: 23);

    private readonly StylePainter _painter = StylePainters.Current;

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
        DrawLayer(center * FarParallax, center * (1 - FarParallax), halfSize, FarLayout, false);
        DrawLayer(center, Vector2.Zero, halfSize, NearLayout, true);
    }

    /// <summary>A number from 0 to 1 that follows from the speck's place in its field, so it keeps it as the view moves.</summary>
    private static float Variety(Vec2 point)
    {
        var bits = ((ulong)(long)System.Math.Round(point.X * 16) << 32) ^ (uint)(long)System.Math.Round(point.Y * 16);
        return (SplitMix.Mix(bits) >> 40) / (float)(1 << 24);
    }

    private void DrawLayer(Vector2 fieldCenter, Vector2 shift, float halfSize, DustLayout layout, bool near)
    {
        foreach (var point in DustField.PointsAround(new Vec2(fieldCenter.X, fieldCenter.Y), halfSize, layout))
        {
            _painter.DrawSpeck(this, new Vector2((float)point.X, (float)point.Y) + shift, near, Variety(point));
        }
    }
}
