using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the player's ship as the fight (<see cref="FightNode"/>) last left it: the hull, the afterburner flame,
/// the dash's side jet (a forward dash shows the afterburner flame), an arrow of its velocity, the turret pointing at the aim and the raised shield. A hit flashes the shield's ring
/// or, when it reached the hull, the hull. Draws nothing until it has its hull, and nothing once the hull is gone
/// (the combat view draws it breaking up).
/// </summary>
public partial class ShipNode : Node2D
{
    private const double ShieldFlashSeconds = 0.15;

    private const double HullFlashSeconds = 0.25;

    private readonly StylePainter _painter = StylePainters.Current;

    private Ship _ship;

    /// <summary>Unit vector in world directions from the ship toward the aim.</summary>
    private Vec2 _aim = new(1, 0);

    /// <summary>The hull outline from the ship data, for drawing; empty until the fight began.</summary>
    private Vector2[] _hull = [];

    /// <summary>Pixels of the shield ring from the ship's center (<see cref="ShieldParameters.Radius"/>).</summary>
    private float _shieldRadius;

    /// <summary>Seconds the shield ring stays bright after a hit.</summary>
    private double _shieldFlash;

    /// <summary>Seconds the hull stays bright after a hit that reached it.</summary>
    private double _hullFlash;

    /// <param name="shieldRadius">Pixels from the ship's center to the shield's ring.</param>
    public void SetHull(Polygon hull, double shieldRadius)
    {
        _hull = [.. hull.Corners.Select(corner => corner.ToGodot())];
        _shieldRadius = (float)shieldRadius;
        QueueRedraw();
    }

    /// <param name="aim">Unit vector in world directions toward where the turret points.</param>
    /// <param name="hits">The turrets' rounds that hit the ship in the last step.</param>
    public void Show(Ship ship, Vec2 aim, IReadOnlyList<ShipHit> hits)
    {
        _ship = ship;
        _aim = aim;
        if (hits.Any(hit => hit.IsShielded))
        {
            _shieldFlash = ShieldFlashSeconds;
        }

        if (hits.Any(hit => hit.Damage > hit.Absorbed))
        {
            _hullFlash = HullFlashSeconds;
        }

        Position = ship.Motion.Position.ToGodot();
        Rotation = (float)ship.Motion.Heading;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_shieldFlash <= 0 && _hullFlash <= 0)
        {
            return;
        }

        _shieldFlash -= delta;
        _hullFlash -= delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_hull.Length == 0 || _ship.IsDestroyed)
        {
            return;
        }

        if (_ship.Shield.On)
        {
            _painter.DrawShield(this, _shieldRadius, _shieldFlash > 0);
        }

        // The arrow and the turret are in world directions, so undo the ship's own rotation while drawing them.
        DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
        _painter.DrawVelocity(this, _ship.Motion.Velocity.ToGodot());
        // The flames are drawn for the hull in the data, so they grow with the spike's hull size (M5).
        DrawSetTransform(Vector2.Zero, 0, Vector2.One * (float)SpikeSettings.HullSize);
        if (_ship.Afterburner.On || _ship.Dash.Direction == DashDirection.Forward)
        {
            _painter.DrawAfterburner(this);
        }

        if (_ship.Dash.Direction is DashDirection.Left or DashDirection.Right)
        {
            _painter.DrawSideDash(this, _ship.Dash.Direction == DashDirection.Right ? 1 : -1);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        _painter.DrawShip(this, _hull, Rotation, _hullFlash > 0);
        DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
        _painter.DrawTurret(this, _aim.ToGodot());
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
