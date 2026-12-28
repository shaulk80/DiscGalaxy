using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the arena from its data: the asteroids and the debris, and the wall around the center through its own layer
/// (<see cref="WallLayer"/>), which redraws every frame. The ship's bounces are Core rules.
/// </summary>
public partial class ArenaField : Node2D
{
    private readonly StylePainter _painter = StylePainters.Current;

    private readonly WallLayer _wall = new() { Name = "Wall" };

    private ArenaLayout? _layout;

    private IReadOnlyList<Vector2[]> _outlines = [];

    public ArenaLayout? Layout
    {
        get => _layout;
        set
        {
            _layout = value;
            _outlines = value?.Asteroids.Select(AsteroidOutline.For).ToList() ?? [];
            _wall.Radius = (float)(value?.Radius ?? 0);
            QueueRedraw();
        }
    }

    /// <summary>Draws the wall again for a view that changed while the arena is paused; the asteroids and the debris are drawn whole.</summary>
    public void RedrawWall()
    {
        _wall.QueueRedraw();
    }

    public override void _Ready()
    {
        // A style may fill asteroids with a texture that repeats (RockSprite).
        TextureRepeat = TextureRepeatEnum.Enabled;

        // Debris is drawn much smaller than its sprites; without their mipmaps it would shimmer as the view moves.
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        AddChild(_wall);
    }

    public override void _Draw()
    {
        if (_layout is null)
        {
            return;
        }

        foreach (var outline in _outlines)
        {
            _painter.DrawAsteroid(this, outline);
        }

        foreach (var piece in _layout.Pieces)
        {
            DrawSetTransform(piece.Position.ToGodot(), (float)piece.Heading, Vector2.One * (float)piece.Scale);
            _painter.DrawDebris(this, piece.Kind.Id, [.. piece.Kind.Shape.Corners.Select(corner => corner.ToGodot())]);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
