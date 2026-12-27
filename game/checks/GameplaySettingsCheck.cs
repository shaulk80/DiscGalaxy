using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the gameplay options in a fight (decision 0065), run headless by scripts/build.ps1 on the training fight.
/// With every option changed: the legend shows at the start and names Ctrl as a toggle, one press of Ctrl drifts with
/// the sign on the HUD until the next press (above the shield's box and no higher than the weapons), only the player's ship has a hull bar, and the view does not lead toward
/// the mouse. With the defaults, the ship drifts, sign included, only while Ctrl is held. The other defaults have their
/// own checks (<see cref="FightHudCheck"/>, <see cref="ArenaViewCheck"/>); that the Settings screen's picks reach the
/// fight is in <see cref="ShellFlowCheck"/>. Run in a window with "-- --shots=&lt;folder&gt;", it saves the screen at
/// each step. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class GameplaySettingsCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    private const int SettleFrames = 10;

    /// <summary>Enough for a leading view to move far (<see cref="ArenaViewCheck"/>).</summary>
    private const int LeadFrames = 60;

    /// <summary>Pixels the view may be off the ship without lead.</summary>
    private const float StillTolerance = 0.01f;

    private static readonly PlayerSettings Changed = PlayerSettings.Defaults with
    {
        DriftToggle = true,
        HullBars = HullBarChoice.Player,
        ShowLegend = true,
        CameraLead = false,
    };

    private SubViewport? _screen;

    private ArenaScreen? _arena;

    private FightNode? _fight;

    private LegendView? _legend;

    private DriftHudView? _sign;

    private HullBarLayer? _bars;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Gameplay settings check passed." : "Gameplay settings check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        if (!await StartFight(Changed))
        {
            return false;
        }

        var passed = TheLegendShowsAtTheStart()
            & await APressTogglesTheDrift()
            & TheSignFitsTheHud()
            & await OnlyThePlayerHasABar()
            & await TheViewStaysOnTheShip();

        _arena!.QueueFree();
        return await StartFight(PlayerSettings.Defaults) && await TheDriftLastsWhileHeld() && passed;
    }

    private async Task<bool> StartFight(PlayerSettings settings)
    {
        _arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        _fight = _arena?.GetNodeOrNull<FightNode>("Fight");
        _legend = _arena?.GetNodeOrNull<LegendView>("Hud/Legend");
        _sign = _arena?.GetNodeOrNull<DriftHudView>("Hud/Drift");
        _bars = _arena?.GetNodeOrNull<HullBarLayer>("HullBars");
        if (_arena is null || _fight is null || _legend is null || _sign is null || _bars is null)
        {
            return CheckTools.Report(false, $"{ArenaScenePath} did not load with the Fight, HullBars, Hud/Legend and Hud/Drift nodes.");
        }

        _arena.Setup(null, TrainingFight);
        _arena.Settings = settings;
        _screen!.AddChild(_arena);
        await CheckTools.WaitPhysicsFrames(this, SettleFrames);
        return CheckTools.Report(_fight.State is not null, $"The training fight starts with {settings}.");
    }

    private bool TheLegendShowsAtTheStart()
    {
        CheckTools.SaveShot(_screen!, "options-legend");
        var keys = _legend!.GetNodeOrNull<Label>("Keys");
        var passed = _legend.Open && !_legend.Prompting && keys is { Visible: true } && keys.Text == ScreenTexts.ArenaLegend(driftToggles: true);
        return CheckTools.Report(passed, $"At the start the legend is {(_legend.Open ? "open" : "hidden")}, its reminder {(_legend.Prompting ? "shown" : "hidden")}.");
    }

    private async Task<bool> APressTogglesTheDrift()
    {
        var before = Drifts(false);
        await PressCtrl();
        CheckTools.SaveShot(_screen!, "options-drift");
        var on = Drifts(true);
        await PressCtrl();
        var off = Drifts(false);
        return CheckTools.Report(before && on && off, $"Drift as a toggle: {Mark(before)} off at the start, {Mark(on)} on after a press, {Mark(off)} off after the next.");
    }

    /// <summary>The boxes of ship systems stand one above the other, the sign on top, no higher than the weapons beside them.</summary>
    private bool TheSignFitsTheHud()
    {
        var weapons = HudRect("Weapons");
        var sign = HudRect("Drift");
        var shield = HudRect("Shield");
        var signature = HudRect("Signature");
        var passed = sign.Position.Y >= weapons.Position.Y && sign.End.Y < shield.Position.Y && shield.End.Y < signature.Position.Y;
        return CheckTools.Report(passed, $"From top to bottom: weapons at {weapons.Position.Y}, drift {sign.Position.Y} to {sign.End.Y}, shield {shield.Position.Y} to {shield.End.Y}, signature from {signature.Position.Y}.");
    }

    private Rect2 HudRect(string name)
    {
        return _arena!.GetNodeOrNull<Control>($"Hud/{name}")?.GetGlobalRect() ?? default;
    }

    private async Task<bool> OnlyThePlayerHasABar()
    {
        _fight!.Change(state => state with
        {
            Ship = state.Ship with { Hull = state.Ship.Hull / 2 },
            Targets = [state.Targets[0].Damaged(state.Targets[0].FullHull / 2), .. state.Targets.Skip(1)],
        });
        await CheckTools.WaitFrames(this, SettleFrames);
        CheckTools.SaveShot(_screen!, "options-bars");
        return CheckTools.Report(_bars!.Shown is [{ Kind: HullBarKind.Player }], $"Bars with a drone and the ship damaged: {string.Join(", ", _bars.Shown.Select(bar => bar.Kind))}, expected Player.");
    }

    private async Task<bool> TheViewStaysOnTheShip()
    {
        _screen!.PushInput(new InputEventMouseMotion { Position = (Vector2)_screen.Size * 0.9f });
        await CheckTools.WaitFrames(this, LeadFrames);
        var offset = _arena!.CameraOffset;
        return CheckTools.Report(offset is { } shift && shift.Length() < StillTolerance, $"Mouse at the bottom right without lead: camera offset {offset}.");
    }

    private async Task<bool> TheDriftLastsWhileHeld()
    {
        CheckTools.SetHeld(Key.Ctrl, true);
        await CheckTools.WaitPhysicsFrames(this, SettleFrames);
        var held = Drifts(true);
        CheckTools.SaveShot(_screen!, "options-drift-held");
        CheckTools.SetHeld(Key.Ctrl, false);
        await CheckTools.WaitPhysicsFrames(this, SettleFrames);
        var released = Drifts(false);
        return CheckTools.Report(held && released, $"Drift by hold: {Mark(held)} on while Ctrl is held, {Mark(released)} off after it.");
    }

    /// <summary>Presses and releases Ctrl, each long enough for the fight to see it.</summary>
    private async Task PressCtrl()
    {
        CheckTools.SetHeld(Key.Ctrl, true);
        await CheckTools.WaitPhysicsFrames(this, SettleFrames);
        CheckTools.SetHeld(Key.Ctrl, false);
        await CheckTools.WaitPhysicsFrames(this, SettleFrames);
    }

    /// <summary>The ship drifts, or not, and the sign on the HUD says so.</summary>
    private bool Drifts(bool expected)
    {
        return _fight!.Drifting == expected && _sign!.IsVisibleInTree() == expected;
    }

    private static string Mark(bool passed)
    {
        return passed ? "ok," : "NOT";
    }
}
