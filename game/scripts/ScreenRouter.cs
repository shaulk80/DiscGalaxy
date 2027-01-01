using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Root of the game: shows one screen at a time and moves between them by the rules in <see cref="ScreenFlow"/>.
/// It keeps the hangar (the hull picked and each hull's weapons, <see cref="Hangar"/>), the picked fight, the custom
/// fight's enemies, the difficulty and the arena for the session: the hangar starts with the first hull of hulls.json and every hull at its starting
/// weapons, the fight as the first the session screen lists, the custom fight's enemies as fights.json starts them, the difficulty as Easy, the arena as the first of data/arenas; that screen changes them, every fight is set up with them, and Refit and Start
/// come back to them. Each launch of a random or the custom fight draws a new seed, which the result screen shows with the report of
/// the fight that just ended (<see cref="ResultPanel"/>). It loads the player's
/// settings at start, gives them to every fight, puts the Settings screen's changes into effect and saves them when that screen is left or the
/// window is closed. Its music player fades to each screen's track (game/data/music.json).
/// </summary>
public partial class ScreenRouter : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    /// <summary>Long enough for a few audio mixes after the music stops (see <see cref="MusicPlayer.StopAll"/>), too short to notice.</summary>
    private const double QuitDelaySeconds = 0.1;

    /// <summary>The seeds of random starts are below this, so they have at most six digits.</summary>
    private const int MaxSeed = 1_000_000;

    private FlowState _state = FlowState.Initial;

    private Node? _current;

    private HullCatalog? _hulls;

    private WeaponCatalog? _catalog;

    private Hangar? _hangar;

    private FightOffer _offer = FightOffer.None;

    private string? _fightId;

    /// <summary>The enemies of the custom fight; null without one.</summary>
    private Lineup? _lineup;

    private Difficulty _difficulty = Difficulty.Easy;

    /// <summary>The id of the arena picked; null for the first.</summary>
    private string? _arenaId;

    /// <summary>The last fight's numbers for the result screen; null until a fight that began has ended.</summary>
    private FightReport? _report;

    private int? _seed;

    private SettingsStore? _settings;

    private MusicPlayer? _music;

    /// <summary>The current screen and last fight outcome; read by the shell flow check.</summary>
    public FlowState State => _state;

    /// <summary>The hull picked and its weapons, or null when the data did not load; read by the shell flow and loadout checks.</summary>
    public Loadout? Loadout => _hangar?.Current;

    /// <summary>Every hull's weapons and the hull picked, or null when the data did not load; read by the loadout check.</summary>
    public Hangar? Hangar => _hangar;

    /// <summary>The id of the fight picked on the session screen, at first the first it lists; null when the fight data did not load. Read by the shell flow check.</summary>
    public string? FightId => _fightId;

    /// <summary>The enemies picked for the custom fight; null when the fight data did not load. Read by the custom fight check.</summary>
    public Lineup? Lineup => _lineup;

    /// <summary>The difficulty picked on the session screen; read by the loadout check.</summary>
    public Difficulty Difficulty => _difficulty;

    /// <summary>The id of the arena picked on the session screen; null when the arena data did not load. Read by the loadout check.</summary>
    public string? ArenaId => _arenaId;

    /// <summary>The seed of the last fight launched; null when it had no random starts. Read by the shell flow check.</summary>
    public int? Seed => _seed;

    /// <summary>Where the settings are loaded from and saved to; the shell flow check sets its own before the router enters the tree.</summary>
    public string SettingsPath { get; set; } = SettingsFile.DefaultPath;

    /// <summary>The player's settings in effect; read by the shell flow check.</summary>
    public PlayerSettings Settings => _settings?.Current ?? PlayerSettings.Defaults;

    /// <summary>The music player, or null when the music data did not load; read by the shell flow check.</summary>
    public MusicPlayer? Music => _music;

    private FightPlan? PickedFight => _offer.Find(_fightId)?.Fight;

    private ArenaLayout? PickedArena => _offer.Arenas.FirstOrDefault(arena => arena.Id == _arenaId) ?? _offer.Arenas.FirstOrDefault();

    /// <summary>True when the picked fight takes the player's lineup.</summary>
    private bool IsCustom => PickedFight?.Custom is not null;

    /// <summary>False while the custom fight is picked without a single ship.</summary>
    private bool CanLaunch => !(IsCustom && _lineup is { IsEmpty: true });

    public override void _Ready()
    {
        GD.Print($"{LegalTexts.ProductName} {ProductVersion.Current} starting.");
        // Closing the window quits through Quit, like the Exit button, so the music is stopped first.
        GetTree().AutoAcceptQuit = false;
        _settings = SettingsStore.Load(SettingsPath);
        LoadLoadout();
        LoadMusic();
        ShowCurrentScreen();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            _settings?.SaveIfChanged();
            Quit();
        }
    }

    /// <summary>
    /// The hulls, the weapon list and the fights by group for the session screen; without them it shows no slots or no
    /// fight list and the error is logged.
    /// </summary>
    private void LoadLoadout()
    {
        var hulls = DataFiles.LoadHulls();
        var catalog = DataFiles.LoadWeapons();
        if (hulls.Value is null || catalog.Value is null)
        {
            GD.PushError(hulls.Error ?? catalog.Error);
            return;
        }

        _hulls = hulls.Value;
        _catalog = catalog.Value;
        _hangar = Hangar.Starting(_hulls);
        var fights = DataFiles.LoadFightOffer();
        if (fights.Value is null)
        {
            GD.PushError(fights.Error);
            return;
        }

        _offer = fights.Value;
        _fightId = _offer.First?.Fight.Id;
        _lineup = _offer.StartingLineup;
        _arenaId = _offer.Arenas[0].Id;
    }

    /// <summary>The music player; without the music data the game plays no music and the error is logged.</summary>
    private void LoadMusic()
    {
        var catalog = DataFiles.LoadMusic();
        if (catalog.Value is null)
        {
            GD.PushError(catalog.Error);
            return;
        }

        _music = new MusicPlayer { Name = "Music" };
        AddChild(_music);
        _music.Load(catalog.Value);
    }

    private void OnFightPicked(string fightId)
    {
        _fightId = fightId;
        GD.Print($"DiscGalaxy: fight {fightId} picked.");
        ShowIfLaunchable();
    }

    private void OnLineupChanged(Lineup lineup)
    {
        _lineup = lineup;
        var picked = lineup.Entries.Where(entry => entry.Count > 0).Select(entry => $"{entry.Count} {entry.Kind.Id}");
        GD.Print($"DiscGalaxy: custom fight with {(lineup.IsEmpty ? "no ships" : string.Join(", ", picked))}.");
        ShowIfLaunchable();
    }

    /// <summary>Greys out Launch while there is nothing to fight.</summary>
    private void ShowIfLaunchable()
    {
        (_current as MenuScreen)?.SetEnabled(FlowAction.Launch, CanLaunch);
    }

    private void OnDifficultyPicked(Difficulty difficulty)
    {
        _difficulty = difficulty;
        GD.Print($"DiscGalaxy: difficulty {difficulty} picked.");
    }

    private void OnArenaPicked(string arenaId)
    {
        _arenaId = arenaId;
        GD.Print($"DiscGalaxy: arena {arenaId} picked.");
    }

    private void OnHangarChanged(Hangar hangar)
    {
        _hangar = hangar;
        var loadout = hangar.Current;
        GD.Print($"DiscGalaxy: loadout {loadout.Hull} with {string.Join(", ", loadout.Slots)}.");
    }

    private void OnActionRequested(FlowAction action)
    {
        var result = ScreenFlow.Apply(_state, action);
        if (!result.IsSuccess)
        {
            GD.PushError(result.Error);
            return;
        }

        if (_state.Screen == Screen.Settings)
        {
            _settings?.SaveIfChanged();
        }

        _state = result.Value;
        ShowCurrentScreen();
    }

    private void ShowCurrentScreen()
    {
        GD.Print($"DiscGalaxy: screen {_state.Screen}.");
        _music?.Show(_state.Screen);
        if (_state.Screen == Screen.Exit)
        {
            Quit();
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

    /// <summary>Stops the music, then quits a moment later, once the audio server has let go of the tracks.</summary>
    private void Quit()
    {
        _music?.StopAll();
        GetTree().CreateTimer(QuitDelaySeconds).Timeout += () => GetTree().Quit();
    }

    private Result<Node> CreateScreen(FlowState state)
    {
        return state.Screen switch
        {
            Screen.Arena => CreateArena(),
            Screen.About => Result<Node>.Ok(new AboutScreen()),
            Screen.Settings => Result<Node>.Ok(CreateSettings()),
            _ => Result<Node>.Ok(CreateMenu(state)),
        };
    }

    private MenuScreen CreateMenu(FlowState state)
    {
        var menu = new MenuScreen();
        menu.Setup(ScreenTexts.MenuFor(state), CreateMenuExtra(state.Screen));
        menu.SetEnabled(FlowAction.Launch, CanLaunch);
        return menu;
    }

    /// <summary>The session screen's fights and slots, the result screen's numbers, or nothing.</summary>
    private Control? CreateMenuExtra(Screen screen)
    {
        if (screen == Screen.Loadout)
        {
            return CreateLoadoutPanel();
        }

        if (screen != Screen.Result || _report is null)
        {
            return null;
        }

        var panel = new ResultPanel();
        panel.Setup(_report, _seed is { } seed ? ScreenTexts.Seed(seed, PickedFight) : null);
        return panel;
    }

    private SettingsScreen CreateSettings()
    {
        var screen = new SettingsScreen();
        screen.Setup(Settings);
        screen.SettingsChanged += settings => _settings?.Change(settings);
        return screen;
    }

    private LoadoutPanel? CreateLoadoutPanel()
    {
        if (_hulls is null || _catalog is null || _hangar is null)
        {
            return null;
        }

        var panel = new LoadoutPanel();
        panel.Setup(_hulls, _catalog, _hangar, _offer, _fightId, _lineup, _difficulty, _arenaId);
        panel.HangarChanged += OnHangarChanged;
        panel.FightPicked += OnFightPicked;
        panel.LineupChanged += OnLineupChanged;
        panel.DifficultyPicked += OnDifficultyPicked;
        panel.ArenaPicked += OnArenaPicked;
        return panel;
    }

    private Result<Node> CreateArena()
    {
        var scene = GD.Load<PackedScene>(ArenaScenePath);
        if (scene?.Instantiate() is not ArenaScreen arena)
        {
            return Result<Node>.Fail($"Cannot load {ArenaScenePath} as an arena screen.");
        }

        _seed = PickedArena is { } picked && PickedFight?.NeedsSeed(picked) == true ? NewSeed() : null;
        arena.Setup(Loadout, _fightId, _seed ?? 0, _difficulty, _lineup, _arenaId);
        arena.Settings = Settings;
        _report = null;
        arena.FightEnded += report => _report = report;

        return Result<Node>.Ok(arena);
    }

    /// <summary>A seed of up to six digits, short enough to read off the result screen.</summary>
    private static int NewSeed()
    {
        return System.Random.Shared.Next(1, MaxSeed);
    }
}
