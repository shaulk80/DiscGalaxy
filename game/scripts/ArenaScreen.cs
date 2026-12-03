using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Root of the arena scene. F2 and F3 step through the camera and style candidates of decision 0003,
/// F4 turns dust trails on and off, F5 steps through the flight assist candidates (until the M2 playtest).
/// Until combat exists, placeholder keys end the fight: F7 win, F8 lose, Esc leave through the exit portal.
/// </summary>
public partial class ArenaScreen : Node2D, IFlowScreen
{
    private ArenaNodes? _nodes;

    private ViewOptions _view = ViewOptions.Default;

    public event Action<FlowAction>? ActionRequested;

    /// <summary>Raised when the player switches camera or style, so the choice can outlive this fight.</summary>
    public event Action<ViewOptions>? ViewChanged;

    /// <summary>The camera and style shown now; read by the arena view check.</summary>
    public ViewOptions View => _view;

    /// <summary>Sets the view to start with; call it before the arena enters the tree.</summary>
    public void Setup(ViewOptions view)
    {
        _view = view;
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
        _nodes.Dust.Ship = _nodes.Ship;
        LoadArena(_nodes);
        ApplyView();
    }

    public override void _Process(double delta)
    {
        if (_nodes is null)
        {
            return;
        }

        var ship = _nodes.Ship;
        _nodes.Status.Text = ScreenTexts.ArenaStatus(_view, ship);
        _nodes.Energy.SetEnergy(ship.Current.Energy, ship.Current.Afterburner.LockedOut);
    }

    /// <summary>The fill of the HUD energy bar, or null when the arena's nodes are missing; read by the flight check.</summary>
    public double? EnergyShown => _nodes?.Energy.Fraction;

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
            case Key.F2:
                SwitchView(_view.WithNextCamera());
                break;
            case Key.F3:
                SwitchView(_view.WithNextStyle());
                break;
            case Key.F4:
                SwitchView(_view.WithTrailsToggled());
                break;
            case Key.F5:
                SwitchAssistMode();
                break;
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

    private void SwitchView(ViewOptions view)
    {
        GetViewport().SetInputAsHandled();
        _view = view;
        GD.Print($"DiscGalaxy: view {_view.Camera}, {_view.Style}, dust trails {_view.DustTrails}.");
        ApplyView();
        ViewChanged?.Invoke(_view);
    }

    private void SwitchAssistMode()
    {
        GetViewport().SetInputAsHandled();
        if (_nodes is null)
        {
            return;
        }

        _nodes.Ship.NextAssistMode();
        GD.Print($"DiscGalaxy: flight assist {_nodes.Ship.AssistMode}.");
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

    private void ApplyView()
    {
        if (_nodes is null)
        {
            return;
        }

        var painter = StylePainters.For(_view.Style);
        _nodes.Background.Color = painter.Background;
        _nodes.Grid.Painter = painter;
        _nodes.Dust.Painter = painter;
        _nodes.Dust.ShowTrails = _view.DustTrails;
        _nodes.Field.Painter = painter;
        _nodes.Ship.Painter = painter;
        _nodes.Camera.Mode = _view.Camera;
    }
}
