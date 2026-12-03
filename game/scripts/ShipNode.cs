using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Placeholder ship: reads keys, calls the Core flight model, draws itself and an arrow of its velocity.
/// W thrusts, A and D turn. The real controls come in M2.
/// </summary>
public partial class ShipNode : Node2D
{
    private const string DataPath = "res://data/ship.json";

    private ShipParameters? _parameters;

    private ShipState _state = new(Vec2.Zero, Vec2.Zero, 0);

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

        var input = new ShipInput(ReadThrust(), ReadTurn());
        _state = ShipMotion.Step(_state, input, _parameters, delta);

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

    private static double ReadThrust()
    {
        return Input.IsPhysicalKeyPressed(Key.W) ? 1 : 0;
    }

    private static double ReadTurn()
    {
        var left = Input.IsPhysicalKeyPressed(Key.A) ? 1 : 0;
        var right = Input.IsPhysicalKeyPressed(Key.D) ? 1 : 0;
        return right - left;
    }
}
