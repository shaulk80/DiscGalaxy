using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A hull the player can fly, on its loadout card: drawn as it looks in the arena (<see cref="StylePainters"/>), nose
/// up, with a gun at rest on each slot's pod. Every hull of the screen is drawn at the same scale, so a larger hull
/// looks larger: the scale fits the largest of them into the icon (<see cref="Reach"/>), with room for a gun to reach
/// past its nose.
/// </summary>
public partial class HullIcon : Control
{
    /// <summary>Pixels of the icon's sides.</summary>
    public const float IconSize = 96;

    /// <summary>Share of the half size the largest hull reaches, so a gun at its nose stays in the icon.</summary>
    private const float Fill = 0.8f;

    /// <summary>Nose up: the hull's +X turned to the screen's -Y.</summary>
    private const float NoseUp = -Mathf.Pi / 2;

    private ShipParameters? _hull;

    private float _reach = 1;

    /// <summary>Pixels from a hull's center to its farthest corner, of the one that reaches farthest; the icons' shared scale.</summary>
    public static float Reach(IEnumerable<ShipParameters> hulls)
    {
        return hulls.Select(hull => (float)hull.HullShape.Reach).DefaultIfEmpty(1).Max();
    }

    /// <summary>Sets the hull to draw; call it before the icon enters the tree.</summary>
    /// <param name="reach">The shared reach of all the icons shown (<see cref="Reach(IEnumerable{ShipParameters})"/>).</param>
    public void Setup(ShipParameters hull, float reach)
    {
        _hull = hull;
        _reach = reach;
        CustomMinimumSize = new Vector2(IconSize, IconSize);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        if (_hull is null)
        {
            return;
        }

        var scale = Mathf.Min(Size.X, Size.Y) / 2 * Fill / _reach;
        DrawSetTransform(Size / 2, NoseUp, new Vector2(scale, scale));
        var outline = _hull.HullShape.Corners.Select(corner => corner.ToGodot()).ToArray();
        StylePainters.Current.DrawShip(this, _hull.Id, outline, NoseUp, 1, false);
        foreach (var slot in _hull.Slots)
        {
            StylePainters.Current.DrawTurret(this, slot.Pod.Point.ToGodot(), Vector2.Right);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
