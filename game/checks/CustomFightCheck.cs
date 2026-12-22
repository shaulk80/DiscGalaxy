using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the custom fight (M10 task 5b, decision 0053), run headless by scripts/build.ps1: starts the real main
/// scene, opens the session screen and picks the custom fight, which must show the lineup fights.json starts it with;
/// then presses the - and + of its counters by focus and Enter. An empty lineup offers no "-" and greys out Launch until
/// a ship or another fight is picked, also when the screen comes back; a full one offers no "+", and all buttons stay inside the view. The lineup is kept when another fight is picked and when the screen is left,
/// the launched arena holds exactly its ships, the result screen shows the seed, and a Refit comes back to it.
/// Exits with code 0 when every step passed, 1 otherwise.
/// Run in a window with "-- --shots=&lt;folder&gt;", it saves the screen as custom-&lt;step&gt;.png.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class CustomFightCheck : Node
{
    private const string MainScenePath = "res://scenes/Main.tscn";

    /// <summary>The check's own settings file, so the player's is never read or written.</summary>
    private const string SettingsPath = "user://checks/custom-fight-settings.json";

    private const string CustomFight = "custom";

    private const string OtherFight = "random";

    private const string Pirate = "pirate";

    private const string Gunship = "brakk-gunship";

    private const string Mortar = "brakk-mortar";

    private const string Mender = "rustborn-mender";

    /// <summary>What the random fight of fights.json spends.</summary>
    private const double RandomBudget = 11;

    private const int FramesBetweenSteps = 3;

    /// <summary>The game quits 0.1 s after its music stops (ScreenRouter); the check waits as long.</summary>
    private const double QuitDelaySeconds = 0.1;

    private ScreenRouter? _router;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        var passed = await RunSteps();
        GD.Print(passed ? "Custom fight check passed." : "Custom fight check FAILED.");
        _router?.Music?.StopAll();
        await ToSignal(GetTree().CreateTimer(QuitDelaySeconds), SceneTreeTimer.SignalName.Timeout);
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        _router = GD.Load<PackedScene>(MainScenePath)?.Instantiate() as ScreenRouter;
        var saved = SettingsFile.Save(SettingsPath, PlayerSettings.Defaults);
        if (!CheckTools.Report(_router is not null && saved.IsSuccess, $"{MainScenePath} loads and the check's settings are written ({saved.Error ?? "ok"})."))
        {
            return false;
        }

        _router!.SettingsPath = SettingsPath;
        _screen = CheckTools.AddGameViewport(this);
        _screen.AddChild(_router);
        await CheckTools.WaitFrames(this, FramesBetweenSteps);
        return await Press(Key.Enter, Screen.Loadout)
            && await ExpectTheStart()
            && await ExpectTheLimits()
            && await ExpectItIsKept()
            && await ExpectTheFight();
    }

    /// <summary>The custom fight picked shows the lineup of fights.json: the gunship and the mortar.</summary>
    private async Task<bool> ExpectTheStart()
    {
        await PickFight(CustomFight);
        return ExpectTheLineup("start", (Gunship, 1), (Mortar, 1));
    }

    /// <summary>Goes down to no ship, which cannot be launched; then a lone mender; then up to a full lineup, which takes no more.</summary>
    private async Task<bool> ExpectTheLimits()
    {
        await PressButton(Counter(Gunship)?.Less, 1);
        await PressButton(Counter(Mortar)?.Less, 1);
        if (!await ExpectNothingToLaunch())
        {
            return false;
        }

        // Enter on the greyed out button must change nothing.
        await PressButton(Counter(Mortar)?.Less, 1);
        await PressButton(Counter(Mender)?.More, 1);
        if (!ExpectTheLineup("lone-mender", (Mender, 1)) || !ExpectLaunch(true, "a lone mender"))
        {
            return false;
        }

        await PressButton(Counter(Gunship)?.More, 3);
        if (!ExpectTheLineup("gunships-at-most", (Gunship, 2), (Mender, 1)))
        {
            return false;
        }

        await PressButton(Counter(Pirate)?.More, 6);
        return ExpectTheLineup("full", (Pirate, 5), (Gunship, 2), (Mender, 1))
            && CheckTools.Report(Counters().All(counter => counter.More.Disabled), "Full: no counter offers one more.");
    }

    /// <summary>Without a ship no counter offers one less and Launch is greyed out, but not for another fight; the screen comes back the same.</summary>
    private async Task<bool> ExpectNothingToLaunch()
    {
        var empty = ExpectTheLineup("empty")
            && CheckTools.Report(Counters().All(counter => counter.Less.Disabled), "Empty: no counter offers one less.")
            && ExpectLaunch(false, "an empty lineup");
        await PickFight(OtherFight);
        var other = ExpectLaunch(true, $"the {OtherFight} fight");
        await PickFight(CustomFight);
        return empty
            && other
            && ExpectLaunch(false, "the custom fight picked again")
            && await Press(Key.Escape, Screen.MainMenu)
            && await Press(Key.Enter, Screen.Loadout)
            && ExpectTheLineup("empty-after-the-menu")
            && ExpectLaunch(false, "the screen opened again");
    }

    private bool ExpectLaunch(bool enabled, string when)
    {
        var launch = Buttons().OfType<Button>().FirstOrDefault(button => button.Text == ScreenTexts.ButtonLabel(FlowAction.Launch));
        return CheckTools.Report(launch is not null && launch.Disabled != enabled, $"Launch with {when}: {(launch is { Disabled: false } ? "works" : "greyed out")}, expected {(enabled ? "works" : "greyed out")}.");
    }

    /// <summary>The lineup comes back after another fight was picked, and after the main menu.</summary>
    private async Task<bool> ExpectItIsKept()
    {
        await PressButton(Counter(Pirate)?.Less, 3);
        await PickFight(OtherFight);
        var hidden = CheckTools.Report(Preview()?.LineupRows is null, $"The {OtherFight} fight shows no counters.");
        await PickFight(CustomFight);
        return hidden
            && ExpectTheLineup("picked-again", (Pirate, 2), (Gunship, 2), (Mender, 1))
            && await Press(Key.Escape, Screen.MainMenu)
            && await Press(Key.Enter, Screen.Loadout)
            && ExpectTheLineup("after-the-menu", (Pirate, 2), (Gunship, 2), (Mender, 1));
    }

    /// <summary>The launched arena holds the lineup's ships and no other; giving up shows the seed, and Refit the lineup.</summary>
    private async Task<bool> ExpectTheFight()
    {
        if (!await Press(Key.Enter, Screen.Arena))
        {
            return false;
        }

        var fight = _router!.GetChildren().OfType<ArenaScreen>().FirstOrDefault()?.GetNodeOrNull<FightNode>("Fight");
        var ships = fight?.State?.Targets.OfType<Enemy>().Select(enemy => enemy.Kind.Id).ToList() ?? [];
        string[] expected = [Pirate, Pirate, Gunship, Gunship, Mender];
        if (!CheckTools.Report(ships.SequenceEqual(expected), $"The arena holds {string.Join(", ", ships)}."))
        {
            return false;
        }

        return await Press(Key.Escape, Screen.Arena)
            && await Press(Key.Enter, Screen.Result)
            && ExpectTheSeed()
            && await Press(Key.Enter, Screen.Loadout)
            && ExpectTheLineup("refit", (Pirate, 2), (Gunship, 2), (Mender, 1));
    }

    private bool ExpectTheSeed()
    {
        var lines = (_router!.FindChild(ResultPanel.NodeName, true, false) as ResultPanel)?.Lines ?? [];
        var seed = _router.Seed;
        return CheckTools.Report(seed is not null && lines.Contains(ScreenTexts.Seed(seed.Value, custom: true)), $"Result: {string.Join(" | ", lines)}.");
    }

    /// <summary>The counters show these counts and 0 for the other kinds, the router holds the same, the line below sums them up, and all is in the view.</summary>
    private bool ExpectTheLineup(string step, params (string Enemy, int Count)[] expected)
    {
        CheckTools.SaveShot(_screen!, $"custom-{step}");
        var rows = Preview()?.LineupRows;
        var counts = expected.ToDictionary(entry => entry.Enemy, entry => entry.Count);
        var lineup = _router!.Lineup;
        var shown = rows?.Counters.ToDictionary(entry => entry.Key, entry => entry.Value.Count) ?? [];
        var matches = shown.Count > 0
            && counts.Keys.All(shown.ContainsKey)
            && shown.All(entry => entry.Value == $"{counts.GetValueOrDefault(entry.Key)}")
            && lineup is not null
            && shown.Keys.All(enemy => lineup.CountOf(enemy) == counts.GetValueOrDefault(enemy))
            && rows!.Summary == ScreenTexts.LineupSummary(lineup, RandomBudget);
        var inView = Preview() is { } preview && IsInView(preview) && Buttons().All(IsInView);
        return CheckTools.Report(matches && inView, $"Lineup {step}: {string.Join(", ", shown.Select(entry => $"{entry.Key} {entry.Value}"))}; \"{rows?.Summary}\"; all in the view: {inView}.");
    }

    private async Task PickFight(string fightId)
    {
        (_router!.FindChild(LoadoutPanel.NodeName, true, false) as LoadoutPanel)?.PickFight(fightId);
        await CheckTools.WaitFrames(this, FramesBetweenSteps);
    }

    /// <summary>Focuses the button and presses Enter, which a greyed out button ignores; a missing button fails the next expectation.</summary>
    private async Task PressButton(Button? button, int times)
    {
        for (var press = 0; button is not null && press < times; press++)
        {
            button.GrabFocus();
            CheckTools.PressAndRelease(_screen!, Key.Enter);
            await CheckTools.WaitFrames(this, 1);
        }
    }

    private async Task<bool> Press(Key key, Screen expected)
    {
        CheckTools.PressAndRelease(_screen!, key);
        await CheckTools.WaitFrames(this, FramesBetweenSteps);
        var screen = _router!.State.Screen;
        return CheckTools.Report(screen == expected, $"{key} leads to {screen}, expected {expected}.");
    }

    private EnemyPreview? Preview()
    {
        return _router!.FindChild(EnemyPreview.NodeName, true, false) as EnemyPreview;
    }

    private IEnumerable<LineupCounter> Counters()
    {
        return Preview()?.LineupRows?.Counters.Values ?? [];
    }

    private LineupCounter? Counter(string enemy)
    {
        return Preview()?.LineupRows?.Counters.GetValueOrDefault(enemy);
    }

    private IEnumerable<BaseButton> Buttons()
    {
        return _router!.FindChildren("*", nameof(BaseButton), true, false).OfType<BaseButton>().Where(button => button.IsVisibleInTree());
    }

    private bool IsInView(Control control)
    {
        return new Rect2(Vector2.Zero, _screen!.Size).Encloses(control.GetGlobalRect());
    }
}
