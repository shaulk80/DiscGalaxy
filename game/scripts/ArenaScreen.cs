using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Root of the arena scene: loads the fight data, hands it to the fight and the field, and updates the HUD.
/// Until combat exists, placeholder keys end the fight: F7 win, F8 lose, Esc leave through the exit portal.
/// </summary>
public partial class ArenaScreen : Node2D, IFlowScreen
{
    private ArenaNodes? _nodes;

    private Loadout? _loadout;

    public event Action<FlowAction>? ActionRequested;

    /// <summary>The weapons picked on the loadout screen; call it before the arena enters the tree. Without it the ship carries ship.json's slots.</summary>
    public void Setup(Loadout loadout)
    {
        _loadout = loadout;
    }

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
        LoadFight(_nodes, _loadout);
    }

    public override void _Process(double delta)
    {
        if (_nodes is null)
        {
            return;
        }

        var fight = _nodes.Fight;
        _nodes.Status.Text = ScreenTexts.ArenaStatus(fight);
        _nodes.Energy.SetEnergy(fight.Current.Energy, fight.Current.Afterburner.LockedOut);
        if (fight.State is { } state)
        {
            _nodes.Weapons.SetArmament(state.Armament, fight.CombinedFireFactor ?? 1);
        }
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

    /// <summary>Starts the fight and draws the arena; without the data nothing moves and the error is logged.</summary>
    private static void LoadFight(ArenaNodes nodes, Loadout? loadout)
    {
        var data = FightData.Load(loadout);
        if (!data.IsSuccess || data.Value is null)
        {
            GD.PushError(data.Error);
            return;
        }

        nodes.Field.Layout = data.Value.Arena;
        nodes.Fight.Begin(data.Value, nodes.Ship, nodes.Combat, nodes.Camera);
        GD.Print("DiscGalaxy: fight data loaded.");
    }
}
