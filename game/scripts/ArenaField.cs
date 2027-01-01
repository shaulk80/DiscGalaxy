using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the arena from its data: the planet or the star through a node of its own (<see cref="ShadedBody"/>), the asteroids and the fixed debris, the loose debris through its own layer
/// (<see cref="LooseLayer"/>), which moves its pieces, and the wall around the center through another
/// (<see cref="WallLayer"/>), which redraws every frame. The ship's bounces are Core rules.
/// </summary>
public partial class ArenaField : Node2D
{
    private readonly StylePainter _painter = StylePainters.Current;

    private readonly WallLayer _wall = new() { Name = "Wall" };

    private readonly LooseLayer _loose = new() { Name = "Loose" };

    /// <summary>The planet or the star; null in an arena without either.</summary>
    private ShadedBody? _body;

    private ArenaLayout? _layout;

    private IReadOnlyList<Vector2[]> _outlines = [];

    /// <summary>Which surface the arena's planet has (<see cref="SurfaceDraw"/>); set it before the layout.</summary>
    public int PlanetSurface { get; set; }

    public ArenaLayout? Layout
    {
        get => _layout;
        set
        {
            _layout = value;
            _outlines = value?.Asteroids.Select(AsteroidOutline.For).ToList() ?? [];
            _wall.Radius = (float)(value?.Radius ?? 0);
            SetBody(value);
            QueueRedraw();
        }
    }

    /// <summary>The loose debris as drawn; read by the loose debris check.</summary>
    public LooseLayer Loose => _loose;

    /// <summary>Draws everything but the wall again, for art values that changed.</summary>
    public void Redraw()
    {
        QueueRedraw();
        _body?.QueueRedraw();
        _loose.Redraw();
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
        AddChild(_loose);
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
            _painter.DrawDebris(this, piece.Kind);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Puts the arena's planet or star in place of the one before; an arena has at most one of them.</summary>
    private void SetBody(ArenaLayout? layout)
    {
        _body?.QueueFree();
        _body = layout switch
        {
            { Planet: { } planet } => new PlanetBody(planet, PlanetSurface),
            { Star: { } star } => new StarBody(star),
            _ => null,
        };
        if (_body is not null)
        {
            AddChild(_body);
        }
    }
}
