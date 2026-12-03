using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Root of the game: shows one screen at a time and moves between them by the rules in <see cref="ScreenFlow"/>.
/// </summary>
public partial class ScreenRouter : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private FlowState _state = FlowState.Initial;

    private Node? _current;

    /// <summary>The current screen and last fight outcome; read by the shell flow check.</summary>
    public FlowState State => _state;

    public override void _Ready()
    {
        ShowCurrentScreen();
    }

    private void OnActionRequested(FlowAction action)
    {
        var result = ScreenFlow.Apply(_state, action);
        if (!result.IsSuccess)
        {
            GD.PushError(result.Error);
            return;
        }

        _state = result.Value;
        ShowCurrentScreen();
    }

    private void ShowCurrentScreen()
    {
        GD.Print($"DiscGalaxy: screen {_state.Screen}.");
        if (_state.Screen == Screen.Exit)
        {
            GetTree().Quit();
            return;
        }

        var created = CreateScreen(_state);
        if (!created.IsSuccess || created.Value is null)
        {
            GD.PushError(created.Error);
            return;
        }

        _current?.QueueFree();
        _current = created.Value;
        if (_current is IFlowScreen screen)
        {
            screen.ActionRequested += OnActionRequested;
        }

        AddChild(_current);
    }

    private static Result<Node> CreateScreen(FlowState state)
    {
        if (state.Screen != Screen.Arena)
        {
            var menu = new MenuScreen();
            menu.Setup(ScreenTexts.MenuFor(state));
            return Result<Node>.Ok(menu);
        }

        var scene = GD.Load<PackedScene>(ArenaScenePath);
        if (scene is null)
        {
            return Result<Node>.Fail($"Cannot load {ArenaScenePath}.");
        }

        return Result<Node>.Ok(scene.Instantiate());
    }
}
