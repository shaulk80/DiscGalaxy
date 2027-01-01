using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Root of the arena scene: loads the fight data, hands it to the fight and the field, and updates the HUD. The
/// fight ends a moment after it is won, lost or left through the exit portal (<see cref="Fight.Outcome"/>), so the last
/// break-up or the jump shows. Esc holds the fight and asks whether to give it up (<see cref="GiveUpPrompt"/>); giving
/// up ends it at once, a loss. The arena runs on during the tactical pause and the question (Arena.tscn: the root
/// always processes, the world's nodes are pausable), so the HUD and the pause overlay follow the weapon keys.
/// </summary>
public partial class ArenaScreen : Node2D, IFlowScreen
{
    /// <summary>Seconds between the outcome and the result screen.</summary>
    private const double EndDelaySeconds = 1.5;

    private ArenaNodes? _nodes;

    /// <summary>Seconds since the fight had its outcome; 0 while it goes on.</summary>
    private double _endedFor;

    private bool _ended;

    private Loadout? _loadout;

    private string? _fightId;

    private int _seed;

    private Difficulty _difficulty;

    private Lineup? _lineup;

    private string? _arenaId;

    public event Action<FlowAction>? ActionRequested;

    /// <summary>Raised just before the fight ends (<see cref="ActionRequested"/>), with its numbers for the result screen; not raised when the fight never began.</summary>
    public event Action<FightReport>? FightEnded;

    /// <summary>The player's settings, whose gameplay options the fight runs with; set before the arena enters the tree.</summary>
    public PlayerSettings Settings { get; set; } = PlayerSettings.Defaults;

    /// <summary>
    /// The hull, weapons, fight, difficulty and arena picked on the loadout screen; call it before the arena enters the tree. Without it
    /// the first hull of hulls.json carries its starting weapons into the first fight of fights.json.
    /// </summary>
    /// <param name="fightId">The id of the fight in fights.json, or null for the first.</param>
    /// <param name="seed">Decides a random fight's enemies and starts, and the custom fight's starts; other fights leave it unused.</param>
    /// <param name="difficulty">How hard the enemies fight.</param>
    /// <param name="lineup">The custom fight's enemies, or null for those it starts a session with; other fights leave it unused.</param>
    /// <param name="arenaId">The id of the arena in data/arenas, or null for the first.</param>
    public void Setup(Loadout? loadout, string? fightId, int seed = 0, Difficulty difficulty = Difficulty.Easy, Lineup? lineup = null, string? arenaId = null)
    {
        _loadout = loadout;
        _fightId = fightId;
        _seed = seed;
        _difficulty = difficulty;
        _lineup = lineup;
        _arenaId = arenaId;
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
        _nodes.Background.Color = StylePainters.Current.Background;
        if (StylePainters.Current.Glows)
        {
            AddChild(new GlowEnvironment());
        }

        HudShade.Outline(_nodes.PortalStatus);
        ApplySettings(_nodes, Settings);
        _nodes.Camera.Zoomed += () => RedrawView(_nodes);
        LoadFight(_nodes, LoadData());
        AddArtReloader(_nodes);
        AddSounds(_nodes.Fight);
        _nodes.GiveUp.Confirmed += GiveUp;
        _nodes.GiveUp.Cancelled += () => _nodes.Fight.Hold(false);
    }

    /// <summary>True while the arena asks whether to give the fight up; read by the shell flow check.</summary>
    public bool AsksToGiveUp => _nodes?.GiveUp.Visible ?? false;

    /// <summary>The fight's sound player, or null when the sound data did not load; read by the checks.</summary>
    public SoundPlayer? Sounds { get; private set; }

    public override void _Process(double delta)
    {
        if (_nodes is null)
        {
            return;
        }

        var fight = _nodes.Fight;
        _nodes.Legend.SetStatus(ScreenTexts.ArenaStatus(fight));
        var ship = fight.Current;
        _nodes.Energy.SetLevel(ship.Energy.Amount, ship.Energy.Fraction, ship.Afterburner.LockedOut, EnergyTint(fight.Signature, ship));
        var hull = fight.HullPoints is > 0 ? ship.Hull / fight.HullPoints.Value : 0;
        _nodes.Hull.SetLevel(ship.Hull, hull, hull < HullBar.LowHull);
        _nodes.Signature.SetSignature(fight.Signature, ship.Signature);
        _nodes.Shield.SetShield(fight.Shield, ship.Shield);
        _nodes.Drift.SetDrift(fight.Drifting, fight.DriftToggles);
        if (fight.State is { } state)
        {
            var combinedFireFactor = fight.CombinedFireFactor ?? 1;
            _nodes.Weapons.SetArmament(state.Armament, state.Mines, combinedFireFactor);
            _nodes.Cloaks.Show(state);
            _nodes.Pause.Show(state, combinedFireFactor);
            _nodes.HullBars.Show(state);
            _nodes.Field.Loose.Show(state.Loose);

            // The pause panel lies where these lines are.
            _nodes.Legend.Visible = !state.Paused;
            _nodes.PortalStatus.Visible = !state.Paused;
            _nodes.PortalStatus.Text = state.Portal is { } portal ? ScreenTexts.PortalStatus(portal) : string.Empty;
            var pointing = state.Outcome is null && !state.Paused;
            _nodes.Portal.Show(state.Portal, pointing);
            _nodes.Missiles.Show(state, pointing);
            _nodes.Teleports.Show(state, pointing);
            WatchOutcome(state.Outcome, delta);
        }
    }

    /// <summary>The fill of the HUD energy bar, or null when the arena's nodes are missing; read by the flight check.</summary>
    public double? EnergyShown => _nodes?.Energy.Fraction;

    /// <summary>Screen pixels per arena pixel, or null when the arena's nodes are missing; read by the zoom check.</summary>
    public double? ZoomShown => _nodes?.Camera.Zoom.X;

    /// <summary>The camera's shift from the ship, in arena pixels, or null when the arena's nodes are missing; read by the arena view check.</summary>
    public Vector2? CameraOffset => _nodes?.Camera.Offset;

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (_ended || _nodes?.Fight.State is not { Outcome: null } || !inputEvent.IsActionPressed("ui_cancel"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        _nodes.Fight.Hold(true);
        _nodes.GiveUp.Open();
    }

    /// <summary>Gives the fight up and ends it at once: the player chose it, so there is nothing to wait for.</summary>
    private void GiveUp()
    {
        if (_nodes is null || _ended)
        {
            return;
        }

        _nodes.Fight.GiveUp();
        if (_nodes.Fight.State?.Outcome is { } outcome)
        {
            End(outcome);
        }
    }

    /// <summary>Counts the time since the outcome and ends the fight once it is up.</summary>
    private void WatchOutcome(FightOutcome? outcome, double delta)
    {
        if (outcome is null || _ended)
        {
            return;
        }

        _endedFor += delta;
        if (_endedFor >= EndDelaySeconds)
        {
            End(outcome.Value);
        }
    }

    private void End(FightOutcome outcome)
    {
        _ended = true;
        if (_nodes?.Fight.State?.Report() is { } report)
        {
            FightEnded?.Invoke(report);
        }

        var action = outcome switch
        {
            FightOutcome.Won => FlowAction.FightWon,
            FightOutcome.Lost => FlowAction.FightLost,
            FightOutcome.GaveUp => FlowAction.FightGivenUp,
            _ => FlowAction.FightFled,
        };
        ActionRequested?.Invoke(action);
    }

    /// <summary>The energy bar's color: grey while it does not recharge (the shield is up, or Overcharge's aftermath), gold while Overcharge runs, null for its own.</summary>
    private static Color? EnergyTint(SignatureParameters? parameters, Ship ship)
    {
        if (ship.Shield.On)
        {
            return SignatureColors.Stalled;
        }

        if (parameters?.Kind != SignatureKind.Overcharge)
        {
            return null;
        }

        return ship.Signature.Phase switch
        {
            SignaturePhase.Running => SignatureColors.Overcharge,
            SignaturePhase.Afterward => SignatureColors.Stalled,
            _ => null,
        };
    }

    /// <summary>Flashes the HUD bar a hit took points from: the energy bar when the shield took it, the hull bar when it got through.</summary>
    private static void FlashBars(ArenaNodes nodes, ShipHit hit)
    {
        if (hit.IsShielded)
        {
            nodes.Energy.Flash();
        }

        if (hit.Damage > hit.Absorbed)
        {
            nodes.Hull.Flash();
        }
    }

    /// <summary>Flashes the HUD bar a pickup filled: the energy bar for energy, the hull bar for a repair.</summary>
    private static void FlashFilledBars(ArenaNodes nodes, FightStep step)
    {
        foreach (var taken in step.Taken)
        {
            var bar = taken.Kind == PickupKind.Repair ? nodes.Hull : nodes.Energy;
            bar.Flash();
        }
    }

    /// <summary>Plays the sounds of each fight step; without the sound data the fight stays silent and the error is logged.</summary>
    private void AddSounds(FightNode fight)
    {
        var catalog = DataFiles.LoadSounds();
        if (!catalog.IsSuccess || catalog.Value is null)
        {
            GD.PushError(catalog.Error);
            return;
        }

        var player = new SoundPlayer { Name = "Sounds" };
        AddChild(player);
        player.Load(catalog.Value);
        Sounds = player;
        fight.Stepped += player.Play;
    }

    /// <summary>The fight's data, once the art values it is drawn with are loaded too; the first error wins.</summary>
    private Result<FightData> LoadData()
    {
        var art = ArtStore.Load();
        return art.IsSuccess ? FightData.Load(_loadout, _fightId, _seed, _difficulty, _lineup, _arenaId) : Result<FightData>.Fail(art.Error ?? "Art data did not load.");
    }

    /// <summary>The key that reloads the art files, only in a game run from the project folder; it redraws the fight at once, also in the tactical pause.</summary>
    private static void AddArtReloader(ArenaNodes nodes)
    {
        if (!ArtReloader.IsAvailable)
        {
            return;
        }

        var reloader = new ArtReloader { Name = "ArtReloader" };
        nodes.Legend.GetParent().AddChild(reloader);
        reloader.Reloaded += () =>
        {
            nodes.Combat.QueueRedraw();
            nodes.Field.Redraw();
        };
    }

    /// <summary>Redraws what is drawn only as far as the view reaches; the pause stops these from redrawing by themselves.</summary>
    private static void RedrawView(ArenaNodes nodes)
    {
        nodes.Backdrop.QueueRedraw();
        nodes.Dust.QueueRedraw();
        nodes.Field.RedrawWall();
    }

    /// <summary>Puts the gameplay options of the Settings screen into effect for this fight (decision 0065).</summary>
    private static void ApplySettings(ArenaNodes nodes, PlayerSettings settings)
    {
        nodes.Fight.DriftToggles = settings.DriftToggle;
        nodes.HullBars.Choice = settings.HullBars;
        nodes.Legend.Start(settings);
        nodes.Camera.Mode = settings.CameraLead ? CameraMode.NorthUpLead : CameraMode.NorthUp;
    }

    /// <summary>Starts the fight and draws the arena; without the data nothing moves and the error is logged.</summary>
    private static void LoadFight(ArenaNodes nodes, Result<FightData> data)
    {
        if (!data.IsSuccess || data.Value is null)
        {
            GD.PushError(data.Error);
            return;
        }

        if (data.Value.Arena.Planet is not null)
        {
            var surface = SurfaceDraw.Next(ArtStore.Current.Planet.Surfaces.Count);
            nodes.Field.PlanetSurface = surface;
            nodes.Combat.PlanetSurface = surface;
        }

        nodes.Field.Layout = data.Value.Arena;
        nodes.Fight.ShipStruck += hit => FlashBars(nodes, hit);
        nodes.Fight.Stepped += step => FlashFilledBars(nodes, step);
        nodes.Pause.Ship = data.Value.Ship;
        nodes.Camera.BeginZoom();
        nodes.HullBars.Ship = data.Value.Ship;
        nodes.Fight.Begin(data.Value, nodes.Ship, nodes.Combat, nodes.Camera);
        GD.Print("DiscGalaxy: fight data loaded.");
    }
}
