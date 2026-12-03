using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The player's ship: reads the flight keys (<see cref="ShipControls"/>), steps the Core ship (motion, energy,
/// afterburner, bounces off the arena), draws itself, its afterburner flame and an arrow of its velocity.
/// It stays still until it has both its own data and the <see cref="Arena"/>.
/// </summary>
public partial class ShipNode : Node2D
{
    private ShipParameters? _parameters;

    private Ship _ship;

    private ShipInput _input = ShipInput.None;

    /// <summary>The hull outline from the ship data, for drawing; empty until the data loaded.</summary>
    private Vector2[] _hull = [];

    private StylePainter _painter = StylePainters.For(ViewOptions.Default.Style);

    public StylePainter Painter
    {
        get => _painter;
        set
        {
            _painter = value;
            QueueRedraw();
        }
    }

    /// <summary>The arena the ship flies in; the arena screen sets it from the arena data.</summary>
    public ArenaLayout? Arena { get; set; }

    public Vector2 WorldVelocity => new((float)_ship.Motion.Velocity.X, (float)_ship.Motion.Velocity.Y);

    /// <summary>Motion, energy and afterburner after the last physics step; read by the HUD and the flight check.</summary>
    public Ship Current => _ship;

    /// <summary>True while the pilot holds the drift key, so flight assist is off.</summary>
    public bool Drifting => _input.Drift;

    /// <summary>True while the pilot holds Shift, whether or not the afterburner burns.</summary>
    public bool AfterburnerHeld => _input.Afterburner;

    /// <summary>The flight assist candidate in use, or null when the ship data did not load.</summary>
    public FlightAssistMode? AssistMode => _parameters?.AssistMode;

    /// <summary>Switches to the next flight assist candidate (F5 while M2 compares them); the data file sets the first.</summary>
    public void NextAssistMode()
    {
        _parameters = _parameters?.WithNextAssistMode();
    }

    /// <summary>The speed limit from the ship data, or null when the data did not load.</summary>
    public double? MaxSpeed => _parameters?.MaxSpeed;

    public override void _Ready()
    {
        var result = DataFiles.LoadShip();
        if (!result.IsSuccess || result.Value is null)
        {
            GD.PushError(result.Error);
            return;
        }

        _parameters = result.Value;
        _hull = [.. _parameters.Hull.Select(corner => new Vector2((float)corner.X, (float)corner.Y))];
        _ship = Ship.Start(_parameters);
        GD.Print("DiscGalaxy: ship data loaded.");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_parameters is null || Arena is null)
        {
            return;
        }

        _input = ShipControls.Read();
        _ship = _ship.Step(_input, _parameters, Arena, delta);
        ShowMotion();
    }

    /// <summary>Puts the ship somewhere else, keeping its energy; for the checks, which start it near a wall or an asteroid.</summary>
    public void Place(ShipState motion)
    {
        _ship = _ship with { Motion = motion };
        ShowMotion();
    }

    public override void _Draw()
    {
        // The arrow is in world directions, so undo the ship's own rotation while drawing it.
        DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
        _painter.DrawVelocity(this, WorldVelocity);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        if (_ship.Afterburner.Burning)
        {
            _painter.DrawAfterburner(this);
        }

        if (_hull.Length > 0)
        {
            _painter.DrawShip(this, _hull, Rotation);
        }
    }

    private void ShowMotion()
    {
        Position = new Vector2((float)_ship.Motion.Position.X, (float)_ship.Motion.Position.Y);
        Rotation = (float)_ship.Motion.Heading;
        QueueRedraw();
    }
}
