using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the player's ship as the fight (<see cref="FightNode"/>) last left it: the hull, the afterburner flame from
/// its engine, the dash's side jets from its thrusters (a forward dash shows the afterburner flame), an arrow of its velocity, a gun on each slot's pod pointing along its aim, the raised shield, and a pulsing gold rim while Overcharge runs. A hit on the shield
/// flashes its ring and ripples along it from where it struck; a hit that reached the hull flashes the hull white-hot
/// (the combat view throws its sparks). Draws nothing until it has its hull, and nothing once the hull is gone (the
/// combat view draws it bursting and breaking up).
/// </summary>
public partial class ShipNode : Node2D
{
    private const double ShieldFlashSeconds = 0.15;

    private const double HullFlashSeconds = 0.25;

    private readonly StylePainter _painter = StylePainters.Current;

    private readonly ShieldRipples _ripples = new();

    private Ship _ship;

    /// <summary>Where each slot's gun sits and points, in world coordinates (<see cref="Armament.Muzzles"/>).</summary>
    private IReadOnlyList<Muzzle> _muzzles = [];

    /// <summary>The hull outline from the ship data, for drawing; empty until the fight began.</summary>
    private Vector2[] _hull = [];

    /// <summary>The hull's id in hulls.json, which names its sprite.</summary>
    private string _hullId = string.Empty;

    /// <summary>What the hull's signature system does, or null for a hull without one.</summary>
    private SignatureKind? _signature;

    /// <summary>Pixels of the shield ring from the ship's center (<see cref="ShieldParameters.Radius"/>).</summary>
    private float _shieldRadius;

    /// <summary>Where the afterburner's flame leaves the hull (<see cref="ShipMounts.Engine"/>).</summary>
    private Vector2 _engine;

    /// <summary>The side thrusters on the left (-Y) and the right (+Y) flank (<see cref="ShipMounts.Thrusters"/>).</summary>
    private Vector2[] _leftThrusters = [];

    private Vector2[] _rightThrusters = [];

    /// <summary>The ship's full hull points (<see cref="ShipParameters.HullPoints"/>), for the share it has left.</summary>
    private double _fullHull = 1;

    /// <summary>Seconds the shield ring stays bright after a hit.</summary>
    private double _shieldFlash;

    /// <summary>Seconds the hull stays bright after a hit that reached it.</summary>
    private double _hullFlash;

    /// <summary>The hull outline and its sprite, the shield ring and the mounts the flames leave from, from the ship data.</summary>
    public void SetHull(ShipParameters ship)
    {
        _hull = [.. ship.HullShape.Corners.Select(corner => corner.ToGodot())];
        _hullId = ship.Id;
        _signature = ship.Signature?.Kind;
        _shieldRadius = (float)ship.Shield.Radius;
        _fullHull = ship.HullPoints;
        _engine = ship.Mounts.Engine.Point.ToGodot();
        _leftThrusters = Points(ship.Mounts.ThrustersOn(-1));
        _rightThrusters = Points(ship.Mounts.ThrustersOn(1));
        QueueRedraw();
    }

    /// <param name="muzzles">Where each slot's gun sits and points, in world coordinates.</param>
    /// <param name="hits">The turrets' rounds that hit the ship in the last step.</param>
    public void Show(Ship ship, IReadOnlyList<Muzzle> muzzles, IReadOnlyList<ShipHit> hits)
    {
        _ship = ship;
        _muzzles = muzzles;
        foreach (var hit in hits.Where(hit => hit.IsShielded))
        {
            _shieldFlash = ShieldFlashSeconds;
            _ripples.Add(null, ship.Motion.Position.ToGodot(), (float)ship.Motion.Heading, hit.Position.ToGodot());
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
        if (_shieldFlash <= 0 && _hullFlash <= 0 && _ripples.IsEmpty)
        {
            return;
        }

        _shieldFlash -= delta;
        _hullFlash -= delta;
        _ripples.Advance(delta);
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

        // The ripples' angles count from the heading, and the node is turned by it, so the ring is drawn with heading 0.
        var ring = new ShieldRing(Vector2.Zero, _shieldRadius, 0);
        foreach (var ripple in _ripples.All)
        {
            _painter.DrawShieldRipple(this, ring, ripple);
        }

        // The arrow and the guns are in world directions, so undo the ship's own rotation while drawing them.
        DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
        _painter.DrawVelocity(this, _ship.Motion.Velocity.ToGodot());
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        if (_ship.Afterburner.On || _ship.Dash.Direction == DashDirection.Forward)
        {
            _painter.DrawAfterburner(this, _engine);
        }

        // A dash to the right pushes off the left flank, and the other way round.
        if (_ship.Dash.Direction == DashDirection.Right)
        {
            _painter.DrawSideDash(this, _leftThrusters, -1);
        }
        else if (_ship.Dash.Direction == DashDirection.Left)
        {
            _painter.DrawSideDash(this, _rightThrusters, 1);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        if (_signature == SignatureKind.Overcharge && _ship.Signature.IsRunning)
        {
            StylePainter.DrawOvercharge(this, _hull);
        }

        _painter.DrawShip(this, _hullId, _hull, Rotation, (float)(_ship.Hull / _fullHull), _hullFlash > 0);
        DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
        foreach (var muzzle in _muzzles)
        {
            _painter.DrawTurret(this, (muzzle.Position - _ship.Motion.Position).ToGodot(), muzzle.Direction.ToGodot());
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static Vector2[] Points(IEnumerable<HullPoint> points)
    {
        return [.. points.Select(point => point.Point.ToGodot())];
    }
}
