using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Root of the arena scene: hands the arena data to the ship and the field and updates the HUD.
/// Until combat exists, placeholder keys end the fight: F7 win, F8 lose, Esc leave through the exit portal.
/// </summary>
public partial class ArenaScreen : Node2D, IFlowScreen
{
    private ArenaNodes? _nodes;

    public event Action<FlowAction>? ActionRequested;

    public override void _Ready()
    {
        var found = ArenaNodes.Find(this);
        if (!found.IsSuccess || found.Value is null)
        {
            GD.PushError(found.Error);
            return;
        }

        _nodes = found.Value;
        _nodes.Hint.Text = ScreenTexts.ArenaHint;
        _nodes.Background.Color = StylePainters.Default.Background;
        LoadArena(_nodes);
    }

    public override void _Process(double delta)
    {
        if (_nodes is null)
        {
            return;
        }

        var ship = _nodes.Ship;
        _nodes.Status.Text = ScreenTexts.ArenaStatus(ship);
        _nodes.Energy.SetEnergy(ship.Current.Energy, ship.Current.Afterburner.LockedOut);
    }

    /// <summary>The fill of the HUD energy bar, or null when the arena's nodes are missing; read by the flight check.</summary>
    public double? EnergyShown => _nodes?.Energy.Fraction;

    /// <summary>The camera's shift from the ship, or null when the arena's nodes are missing; read by the arena view check.</summary>
    public Vector2? CameraOffset => _nodes?.Camera.Offset;

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_cancel"))
        {
            Handle(FlowAction.FightFled);
            return;
        }

        if (inputEvent is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        switch (key.PhysicalKeycode)
        {
            case Key.F7:
                Handle(FlowAction.FightWon);
                break;
            case Key.F8:
                Handle(FlowAction.FightLost);
                break;
        }
    }

    private void Handle(FlowAction action)
    {
        GetViewport().SetInputAsHandled();
        ActionRequested?.Invoke(action);
    }

    /// <summary>Hands the arena data to the ship and the field; without it the ship stays still and the error is logged.</summary>
    private static void LoadArena(ArenaNodes nodes)
    {
        var arena = DataFiles.LoadArena();
        if (!arena.IsSuccess || arena.Value is null)
        {
            GD.PushError(arena.Error);
            return;
        }

        nodes.Ship.Arena = arena.Value;
        nodes.Field.Layout = arena.Value;
        GD.Print("DiscGalaxy: arena data loaded.");
    }
}
