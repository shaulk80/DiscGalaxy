using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the player's ship as the fight (<see cref="FightNode"/>) last left it: the hull, the afterburner flame,
/// an arrow of its velocity and the turret pointing at the aim. Draws nothing until it has its hull.
/// </summary>
public partial class ShipNode : Node2D
{
    private readonly StylePainter _painter = StylePainters.Default;

    private Ship _ship;

    /// <summary>Unit vector in world directions from the ship toward the aim.</summary>
    private Vec2 _aim = new(1, 0);

    /// <summary>The hull outline from the ship data, for drawing; empty until the fight began.</summary>
    private Vector2[] _hull = [];

    public void SetHull(Polygon hull)
    {
        _hull = [.. hull.Corners.Select(corner => corner.ToGodot())];
        QueueRedraw();
    }

    /// <param name="aim">Unit vector in world directions toward where the turret points.</param>
    public void Show(Ship ship, Vec2 aim)
    {
        _ship = ship;
        _aim = aim;
        Position = ship.Motion.Position.ToGodot();
        Rotation = (float)ship.Motion.Heading;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_hull.Length == 0)
        {
            return;
        }

        // The arrow and the turret are in world directions, so undo the ship's own rotation while drawing them.
        DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
        _painter.DrawVelocity(this, _ship.Motion.Velocity.ToGodot());
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        if (_ship.Afterburner.Burning)
        {
            _painter.DrawAfterburner(this);
        }

        _painter.DrawShip(this, _hull, Rotation);
        DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
        _painter.DrawTurret(this, _aim.ToGodot());
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
