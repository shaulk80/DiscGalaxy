using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// One ship of a fight's roster, drawn as it looks in the arena (the sprite style, <see cref="StylePainters"/>), nose up
/// and scaled to fill the icon, whatever its hull size.
/// </summary>
public partial class RosterIcon : Control
{
    /// <summary>Share of the half size the hull's farthest corner reaches, so the sprite keeps a margin.</summary>
    private const float Fill = 0.9f;

    /// <summary>Nose up: the hull's +X turned to the screen's -Y.</summary>
    private const float NoseUp = -Mathf.Pi / 2;

    private RosterLine? _line;

    /// <summary>Sets the ship to draw; call it before the icon enters the tree.</summary>
    /// <param name="size">The icon's width and height, in pixels.</param>
    public void Setup(RosterLine line, float size)
    {
        _line = line;
        CustomMinimumSize = new Vector2(size, size);
    }

    public override void _Draw()
    {
        if (_line is null)
        {
            return;
        }

        var center = Size / 2;
        var reach = Mathf.Min(Size.X, Size.Y) / 2 * Fill;
        if (_line.Kind is { } kind)
        {
            DrawEnemy(kind, center, reach);
            return;
        }

        StylePainters.Current.DrawDrone(this, center, reach, 1, false, _line.Ship == RosterShip.Turret);
    }

    private void DrawEnemy(EnemyKind kind, Vector2 center, float reach)
    {
        var hull = kind.HullShape;
        var scale = reach / (float)hull.Reach;
        var outline = hull.Corners.Select(corner => center + (corner.ToGodot() * scale).Rotated(NoseUp)).ToArray();
        StylePainters.Current.DrawEnemy(this, kind.Id, outline, center, NoseUp, reach, 1, false, false);
    }
}
