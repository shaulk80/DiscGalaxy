using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The player's ship: reads the flight keys (<see cref="ShipControls"/>), calls the Core flight model, draws
/// itself and an arrow of its velocity.
/// </summary>
public partial class ShipNode : Node2D
{
    private const string DataPath = "res://data/ship.json";

    private ShipParameters? _parameters;

    private ShipState _state = new(Vec2.Zero, Vec2.Zero, 0);

    private ShipInput _input = ShipInput.None;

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

    public Vector2 WorldVelocity => new((float)_state.Velocity.X, (float)_state.Velocity.Y);

    /// <summary>Position, velocity and heading after the last physics step; read by the flight check.</summary>
    public ShipState State => _state;

    /// <summary>True while the pilot holds the drift key, so flight assist is off.</summary>
    public bool Drifting => _input.Drift;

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
        var result = LoadParameters();
        if (!result.IsSuccess)
        {
            GD.PushError(result.Error);
            return;
        }

        _parameters = result.Value;
        GD.Print("DiscGalaxy: ship data loaded.");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_parameters is null)
        {
            return;
        }

        _input = ShipControls.Read();
        _state = ShipMotion.Step(_state, _input, _parameters, delta);

        Position = new Vector2((float)_state.Position.X, (float)_state.Position.Y);
        Rotation = (float)_state.Heading;
        QueueRedraw();
    }

    public override void _Draw()
    {
        // The arrow is in world directions, so undo the ship's own rotation while drawing it.
        DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
        _painter.DrawVelocity(this, WorldVelocity);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        _painter.DrawShip(this, Rotation);
    }

    private static Result<ShipParameters> LoadParameters()
    {
        using var file = Godot.FileAccess.Open(DataPath, Godot.FileAccess.ModeFlags.Read);
        if (file is null)
        {
            return Result<ShipParameters>.Fail($"Cannot open {DataPath}: {Godot.FileAccess.GetOpenError()}");
        }

        return ShipParameters.Parse(file.GetAsText());
    }
}
