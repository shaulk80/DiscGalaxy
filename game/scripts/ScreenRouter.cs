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

    /// <summary>Camera and style picked in the arena; kept for the next fight of this session.</summary>
    private ViewOptions _view = ViewOptions.Default;

    /// <summary>The current screen and last fight outcome; read by the shell flow check.</summary>
    public FlowState State => _state;

    public override void _Ready()
    {
        GD.Print($"{LegalTexts.ProductName} {ProductVersion.Current} starting.");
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

    private Result<Node> CreateScreen(FlowState state)
    {
        return state.Screen switch
        {
            Screen.Arena => CreateArena(),
            Screen.About => Result<Node>.Ok(new AboutScreen()),
            _ => Result<Node>.Ok(CreateMenu(state)),
        };
    }

    private static MenuScreen CreateMenu(FlowState state)
    {
        var menu = new MenuScreen();
        menu.Setup(ScreenTexts.MenuFor(state));
        return menu;
    }

    private Result<Node> CreateArena()
    {
        var scene = GD.Load<PackedScene>(ArenaScenePath);
        if (scene?.Instantiate() is not ArenaScreen arena)
        {
            return Result<Node>.Fail($"Cannot load {ArenaScenePath} as an arena screen.");
        }

        arena.Setup(_view);
        arena.ViewChanged += view => _view = view;
        return Result<Node>.Ok(arena);
    }
}
