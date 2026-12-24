using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the player's ship as the fight (<see cref="FightNode"/>) last left it: the hull, the afterburner flame from
/// its engine, the dash's side jets from its thrusters (a forward dash shows the afterburner flame), an arrow of its velocity, a gun on each slot's pod pointing along its aim, the raised shield, a pulsing gold rim while Overcharge runs, while Ram runs a hot glow on the side of the hull that leads the lunge, with the afterburner flame or the side jets that push it that way, and while Reflect runs a mint mirror ring at the shield's radius. A hit on the shield
/// or a round reflected flashes its ring and ripples along it from where it struck; a hit that reached the hull flashes the hull white-hot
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

    /// <summary>The hull outline in ship coordinates, for the side that leads Ram's lunge.</summary>
    private Polygon? _hullShape;

    /// <summary>Ram's values, for the width of the side that rams (<see cref="RamParameters.HalfAngle"/>); null for a hull without Ram.</summary>
    private RamParameters? _ram;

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
        _hullShape = ship.HullShape;
        _ram = ship.Signature?.Kind == SignatureKind.Ram ? ship.Signature.Ram : null;
        _shieldRadius = (float)ship.Shield.Radius;
        _fullHull = ship.HullPoints;
        _engine = ship.Mounts.Engine.Point.ToGodot();
        _leftThrusters = Points(ship.Mounts.ThrustersOn(-1));
        _rightThrusters = Points(ship.Mounts.ThrustersOn(1));
        QueueRedraw();
    }

    /// <param name="muzzles">Where each slot's gun sits and points, in world coordinates.</param>
    /// <param name="hits">What hit the ship in the last step; the quiet steps of a burn (<see cref="ShipHit.Quiet"/>) show nothing.</param>
    /// <param name="reflections">The rounds Reflect sent back in the last step.</param>
    public void Show(Ship ship, IReadOnlyList<Muzzle> muzzles, IReadOnlyList<ShipHit> hits, IReadOnlyList<RoundReflected> reflections)
    {
        _ship = ship;
        _muzzles = muzzles;
        var struck = hits.Where(hit => hit.IsShielded && !hit.Quiet).Select(hit => hit.Position).Concat(reflections.Select(reflection => reflection.Position));
        foreach (var point in struck)
        {
            _shieldFlash = ShieldFlashSeconds;
            _ripples.Add(null, ship.Motion.Position.ToGodot(), (float)ship.Motion.Heading, point.ToGodot());
        }

        if (hits.Any(hit => hit.Damage > hit.Absorbed && !hit.Quiet))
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

        if (Runs(SignatureKind.Reflect))
        {
            StylePainter.DrawReflect(this, _shieldRadius, _shieldFlash > 0);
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
        var ramming = Runs(SignatureKind.Ram);
        var push = ramming && _ship.Dash.Direction == DashDirection.None ? LungePush() : _ship.Dash.Direction;
        if (_ship.Afterburner.On || push == DashDirection.Forward)
        {
            _painter.DrawAfterburner(this, _engine);
        }

        // A push to the right comes off the left flank, and the other way round.
        if (push == DashDirection.Right)
        {
            _painter.DrawSideDash(this, _leftThrusters, -1);
        }
        else if (push == DashDirection.Left)
        {
            _painter.DrawSideDash(this, _rightThrusters, 1);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        if (Runs(SignatureKind.Overcharge))
        {
            StylePainter.DrawOvercharge(this, _hull);
        }

        if (ramming)
        {
            StylePainter.DrawRam(this, LeadingSide());
        }

        _painter.DrawShip(this, _hullId, _hull, Rotation, (float)(_ship.Hull / _fullHull), _hullFlash > 0);
        DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
        foreach (var muzzle in _muzzles)
        {
            _painter.DrawTurret(this, (muzzle.Position - _ship.Motion.Position).ToGodot(), muzzle.Direction.ToGodot());
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Ram's lunge relative to the nose, in radians: positive toward the ship's right.</summary>
    private double LungeAngle()
    {
        return Mathf.Wrap(RamParameters.Leading(_ship.Motion) - _ship.Motion.Heading, -Mathf.Pi, Mathf.Pi);
    }

    /// <summary>What pushes the lunge on: the afterburner within 45 degrees of the nose, a flank's jets off to a side; nothing backward.</summary>
    private DashDirection LungePush()
    {
        var angle = LungeAngle();
        return System.Math.Abs(angle) switch
        {
            <= Mathf.Pi / 4 => DashDirection.Forward,
            <= 3 * Mathf.Pi / 4 => angle > 0 ? DashDirection.Right : DashDirection.Left,
            _ => DashDirection.None,
        };
    }

    /// <summary>The part of the hull outline that leads the lunge and rams, in ship coordinates; empty for a hull without Ram.</summary>
    private Vector2[] LeadingSide()
    {
        if (_ram is null || _hullShape is null)
        {
            return [];
        }

        // Turned so the lunge lies along +X, the side never spans the half turn where angles wrap round.
        var angle = LungeAngle();
        var turned = _hullShape.Placed(Vec2.Zero, -angle);
        return [.. OutlineArc.Between(turned, -_ram.HalfAngle, _ram.HalfAngle).Select(point => point.Rotated(angle).ToGodot())];
    }

    /// <summary>True while the hull's signature system is of that kind and runs.</summary>
    private bool Runs(SignatureKind kind)
    {
        return _signature == kind && _ship.Signature.IsRunning;
    }

    private static Vector2[] Points(IEnumerable<HullPoint> points)
    {
        return [.. points.Select(point => point.Point.ToGodot())];
    }
}
