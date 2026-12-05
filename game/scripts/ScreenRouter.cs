using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Root of the game: shows one screen at a time and moves between them by the rules in <see cref="ScreenFlow"/>.
/// It keeps the loadout for the session: it starts as ship.json's slots, the loadout screen changes it and every
/// fight is armed with it.
/// </summary>
public partial class ScreenRouter : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private FlowState _state = FlowState.Initial;

    private Node? _current;

    private WeaponCatalog? _catalog;

    private Loadout? _loadout;

    /// <summary>The current screen and last fight outcome; read by the shell flow check.</summary>
    public FlowState State => _state;

    /// <summary>The weapons picked for the slots, or null when the data did not load; read by the shell flow check.</summary>
    public Loadout? Loadout => _loadout;

    public override void _Ready()
    {
        GD.Print($"{LegalTexts.ProductName} {ProductVersion.Current} starting.");
        LoadLoadout();
        ShowCurrentScreen();
    }

    /// <summary>The weapon list and ship.json's slots for the loadout screen; without them it shows no slots and the error is logged.</summary>
    private void LoadLoadout()
    {
        var ship = DataFiles.LoadShip();
        var catalog = DataFiles.LoadWeapons();
        if (ship.Value is null || catalog.Value is null)
        {
            GD.PushError(ship.Error ?? catalog.Error);
            return;
        }

        _catalog = catalog.Value;
        _loadout = new Loadout(ship.Value.Slots);
    }

    private void OnSlotPicked(int slot, string weaponId)
    {
        _loadout = _loadout?.Pick(slot, weaponId);
        GD.Print($"DiscGalaxy: slot {slot + 1} holds {weaponId}.");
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

    private MenuScreen CreateMenu(FlowState state)
    {
        var menu = new MenuScreen();
        var slots = state.Screen == Screen.Loadout ? CreateLoadoutPanel() : null;
        menu.Setup(ScreenTexts.MenuFor(state), slots);
        return menu;
    }

    private LoadoutPanel? CreateLoadoutPanel()
    {
        if (_catalog is null || _loadout is null)
        {
            return null;
        }

        var panel = new LoadoutPanel();
        panel.Setup(_catalog.Weapons, _loadout);
        panel.SlotPicked += OnSlotPicked;
        return panel;
    }

    private Result<Node> CreateArena()
    {
        var scene = GD.Load<PackedScene>(ArenaScenePath);
        if (scene?.Instantiate() is not ArenaScreen arena)
        {
            return Result<Node>.Fail($"Cannot load {ArenaScenePath} as an arena screen.");
        }

        if (_loadout is not null)
        {
            arena.Setup(_loadout);
        }

        return Result<Node>.Ok(arena);
    }
}
