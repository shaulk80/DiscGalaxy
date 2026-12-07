using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>Draws the arena from its data: the wall around the center and the asteroids. The ship's bounces are Core rules.</summary>
public partial class ArenaField : Node2D
{
    private readonly StylePainter _painter = StylePainters.Current;

    private ArenaLayout? _layout;

    private IReadOnlyList<Vector2[]> _outlines = [];

    public ArenaLayout? Layout
    {
        get => _layout;
        set
        {
            _layout = value;
            _outlines = value?.Asteroids.Select(AsteroidOutline.For).ToList() ?? [];
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        // A style may fill asteroids with a texture that repeats (RockSprite).
        TextureRepeat = TextureRepeatEnum.Enabled;
    }

    public override void _Draw()
    {
        if (_layout is null)
        {
            return;
        }

        _painter.DrawWall(this, (float)_layout.Radius);
        foreach (var outline in _outlines)
        {
            _painter.DrawAsteroid(this, outline);
        }
    }
}
