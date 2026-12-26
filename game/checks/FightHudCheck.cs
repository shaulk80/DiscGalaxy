using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the hull bars and the legend (decision 0064), run headless by scripts/build.ps1 on the training fight. The
/// legend and the status line are hidden at the start, with the portal's countdown and "F1: controls" on the screen;
/// F1 shows and hides them, does nothing in the tactical pause, and in a second fight the reminder goes by itself.
/// No bar shows while all ships are whole; a damaged drone and the damaged ship get one each, not in the pause.
/// Run in a window with "-- --shots=&lt;folder&gt;", it saves the screen at each step. Exit code 0 on success. Not
/// exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class FightHudCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    private const int WarmupFrames = 10;

    private const int SettleFrames = 3;

    /// <summary>Longest wait for the reminder of F1 to go: it shows for 6 s.</summary>
    private const ulong MaxPromptMilliseconds = 9000;

    /// <summary>Hull left of the damaged drone and ship; the ship's is low.</summary>
    private const double TargetLeft = 0.5;

    private const double ShipLeft = 0.25;

    private SubViewport? _screen;

    private ArenaScreen? _arena;

    private FightNode? _fight;

    private LegendView? _legend;

    private Label? _portal;

    private HullBarLayer? _bars;

    public override async void _Ready()
    {
        // The check runs on while the tree is paused, as the arena root does.
        ProcessMode = ProcessModeEnum.Always;
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Fight HUD check passed." : "Fight HUD check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        if (!await StartFight())
        {
            return false;
        }

        var passed = StartsWithTheLegendHidden()
            & await F1ShowsAndHidesTheLegend()
            & await DamagedShipsHaveBars()
            & await ThePauseHidesBoth();

        _arena!.QueueFree();
        return await StartFight() && await TheReminderGoesByItself() && passed;
    }

    private async Task<bool> StartFight()
    {
        _arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        _fight = _arena?.GetNodeOrNull<FightNode>("Fight");
        _legend = _arena?.GetNodeOrNull<LegendView>("Hud/Legend");
        _portal = _arena?.GetNodeOrNull<Label>("Hud/PortalStatus");
        _bars = _arena?.GetNodeOrNull<HullBarLayer>("HullBars");
        if (_arena is null || _fight is null || _legend is null || _portal is null || _bars is null)
        {
            return CheckTools.Report(false, $"{ArenaScenePath} did not load with the Fight, HullBars, Hud/Legend and Hud/PortalStatus nodes.");
        }

        _arena.Setup(null, TrainingFight);
        _screen!.AddChild(_arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        return CheckTools.Report(_fight.State is not null, "The training fight starts.");
    }

    private bool StartsWithTheLegendHidden()
    {
        CheckTools.SaveShot(_screen!, "hud-start");
        return CheckTools.Report(
            LegendShows(false) && Shows("Prompt") && _portal!.Text.StartsWith("Exit portal: opens in", System.StringComparison.Ordinal) && _portal.IsVisibleInTree(),
            $"At the start: {Describe()}.");
    }

    private async Task<bool> F1ShowsAndHidesTheLegend()
    {
        await PressAndSettle(Key.F1);
        CheckTools.SaveShot(_screen!, "hud-legend");
        var opened = CheckTools.Report(LegendShows(true) && !Shows("Prompt") && _portal!.IsVisibleInTree(), $"After F1: {Describe()}.");
        await PressAndSettle(Key.F1);
        return CheckTools.Report(LegendShows(false) && !Shows("Prompt") && _portal!.IsVisibleInTree(), $"After F1 again: {Describe()}.") & opened;
    }

    private async Task<bool> DamagedShipsHaveBars()
    {
        var whole = _bars!.Shown.Count;
        _fight!.Change(state => state with
        {
            Ship = state.Ship with { Hull = _fight.HullPoints!.Value * ShipLeft },
            Targets = [state.Targets[0].Damaged(state.Targets[0].FullHull * (1 - TargetLeft)), .. state.Targets.Skip(1)],
        });
        await CheckTools.WaitFrames(this, SettleFrames);
        CheckTools.SaveShot(_screen!, "hud-bars");
        var shown = _bars.Shown;
        var passed = whole == 0
            && shown is [{ Kind: HullBarKind.Target } target, { Kind: HullBarKind.Player, IsLow: true } player]
            && Mathf.IsEqualApprox(target.Fraction, TargetLeft)
            && Mathf.IsEqualApprox(player.Fraction, ShipLeft)
            && player.Center == _fight.Current.Motion.Position;
        return CheckTools.Report(passed, $"Bars while all are whole: {whole}; with a drone and the ship damaged: {string.Join(", ", shown.Select(bar => $"{bar.Kind} {bar.Fraction:0.00}"))}.");
    }

    /// <summary>The pause has marks and a panel of its own; F1 must not open the legend behind them.</summary>
    private async Task<bool> ThePauseHidesBoth()
    {
        await PressAndSettle(Key.Space);
        await PressAndSettle(Key.F1);
        CheckTools.SaveShot(_screen!, "hud-pause");
        var hidden = _fight!.State!.Paused && _bars!.Shown.Count == 0 && !_legend!.IsVisibleInTree() && !_portal!.IsVisibleInTree();
        await PressAndSettle(Key.Space);
        var back = !_fight.State.Paused && _bars!.Shown.Count == 2 && LegendShows(false) && _portal!.IsVisibleInTree();
        return CheckTools.Report(hidden && back, $"The pause {(hidden ? "hides" : "does not hide")} bars, legend and portal line; after F1 in it and Space: {_bars!.Shown.Count} bars, {Describe()}.");
    }

    private async Task<bool> TheReminderGoesByItself()
    {
        var atStart = Shows("Prompt") && _legend!.Prompting;
        var start = Time.GetTicksMsec();
        while (Shows("Prompt") && Time.GetTicksMsec() - start < MaxPromptMilliseconds)
        {
            await CheckTools.WaitFrames(this, 1);
        }

        var seconds = (Time.GetTicksMsec() - start) / 1000.0;
        return CheckTools.Report(atStart && LegendShows(false) && !Shows("Prompt"), $"In a new fight, {seconds:0.0} s later without F1: {Describe()}.");
    }

    private bool LegendShows(bool expected)
    {
        return Shows("Keys") == expected && Shows("Status") == expected && _legend!.Open == expected;
    }

    private bool Shows(string label)
    {
        return _legend!.GetNodeOrNull<Label>(label) is { } found && found.IsVisibleInTree() && found.Text.Length > 0;
    }

    private string Describe()
    {
        return $"keys {Shown("Keys")}, status line {Shown("Status")}, reminder {Shown("Prompt")}, portal line '{(_portal!.IsVisibleInTree() ? _portal.Text : "hidden")}'";
    }

    private string Shown(string label)
    {
        return Shows(label) ? "shown" : "hidden";
    }

    private async Task PressAndSettle(Key key)
    {
        CheckTools.PressAndRelease(_screen!, key);
        await CheckTools.WaitFrames(this, SettleFrames);
    }
}
