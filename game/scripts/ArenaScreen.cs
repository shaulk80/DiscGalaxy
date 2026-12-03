using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Root of the arena scene. Until combat exists, placeholder keys end the fight:
/// F7 win, F8 lose, Esc leave through the exit portal.
/// </summary>
public partial class ArenaScreen : Node2D, IFlowScreen
{
    private const string HintPath = "Hud/Hint";

    public event Action<FlowAction>? ActionRequested;

    public override void _Ready()
    {
        var hint = GetNodeOrNull<Label>(HintPath);
        if (hint is null)
        {
            GD.PushError($"Arena scene has no {HintPath} label.");
            return;
        }

        hint.Text = ScreenTexts.ArenaHint;
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        var action = EndActionFor(inputEvent);
        if (action is null)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        ActionRequested?.Invoke(action.Value);
    }

    private static FlowAction? EndActionFor(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_cancel"))
        {
            return FlowAction.FightFled;
        }

        if (inputEvent is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return null;
        }

        return key.PhysicalKeycode switch
        {
            Key.F7 => FlowAction.FightWon,
            Key.F8 => FlowAction.FightLost,
            _ => null,
        };
    }
}
