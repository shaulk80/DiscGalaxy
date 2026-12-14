using System;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the game shell, run headless by scripts/build.ps1: starts the real main scene, presses keys
/// through every screen and path, checks the About text, the Settings screen (<see cref="SettingsSteps"/>) and each screen's music (<see cref="MusicSteps"/>), picks the beam for slot 1 on the first loadout screen and
/// checks that every fight after it is armed with the picked loadout, picks the random fight on the fourth loadout
/// screen and checks that the fights before it hold no enemy and the ones after it do, that each loadout screen previews
/// its fight's ships (the random fight's kinds "up to" their most) and that a Refit comes back with the picks kept, that
/// the result of a random fight shows its seed, wins one fight, loses another and leaves a third
/// through the exit portal by deciding it (every drone broken, a turret's hit for the whole hull, the ship put in the
/// opened portal to charge), waits for the result screen and checks its report (time, kills, the killing blow and the
/// damage by source), gives the fourth up with Esc and Enter after going back to it once with a second Esc, and exits with code 0 when each key led to the expected screen, 1 otherwise.
/// Run in a window with "-- --shots=&lt;folder&gt;", it saves each loadout screen there as loadout-&lt;visit&gt;.png and each result screen as result-&lt;outcome&gt;.png.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class ShellFlowCheck : Node
{
    private const string MainScenePath = "res://scenes/Main.tscn";

    private const int FramesBetweenSteps = 3;

    private const float CenterTolerance = 2;

    private const string PickedWeapon = "beam";

    /// <summary>The fight picked on the loadout screen before the last two fights (fights.json): the random fight.</summary>
    private const string PickedFight = "random";

    /// <summary>The fight the session screen lists first (fights.json), picked until the player picks another.</summary>
    private const string FirstFight = "training";

    /// <summary>The visit to the loadout screen (counted from 1) on which the fight is picked; the visit after it comes from a Refit.</summary>
    private const int FightPickVisit = 4;

    /// <summary>Longest wait for a decided fight to show the result screen: the arena waits 1.5 s, after the portal's charge of 2 s.</summary>
    private const ulong MaxEndWaitMilliseconds = 5000;

    /// <summary>The game quits 0.1 s after Exit (ScreenRouter); the check quits on its own only if it has not.</summary>
    private const double QuitFallbackSeconds = 2;

    private static readonly ShellCheckStep[] Steps =
    [
        new(Key.Down, Screen.MainMenu),
        new(Key.Enter, Screen.Settings),
        new(Key.Escape, Screen.MainMenu),
        new(Key.Down, Screen.MainMenu),
        new(Key.Down, Screen.MainMenu),
        new(Key.Enter, Screen.About),
        new(Key.Escape, Screen.MainMenu),
        new(Key.Down, Screen.MainMenu),
        new(Key.Down, Screen.MainMenu),
        new(Key.Enter, Screen.About),
        new(Key.Enter, Screen.MainMenu),
        new(Key.Down, Screen.MainMenu),
        new(Key.Enter, Screen.Settings),
        new(Key.Enter, Screen.MainMenu),
        new(Key.Enter, Screen.Loadout),
        new(Key.Enter, Screen.Arena),
        new(Key.None, Screen.Result, FightOutcome.Won),
        new(Key.Enter, Screen.Loadout),
        new(Key.Escape, Screen.MainMenu),
        new(Key.Enter, Screen.Loadout),
        new(Key.Enter, Screen.Arena),
        new(Key.None, Screen.Result, FightOutcome.Lost),
        new(Key.Escape, Screen.MainMenu),
        new(Key.Enter, Screen.Loadout),
        new(Key.Enter, Screen.Arena),
        new(Key.None, Screen.Result, FightOutcome.Fled),
        new(Key.Enter, Screen.Loadout),
        new(Key.Enter, Screen.Arena),
        new(Key.Escape, Screen.Arena, AsksToGiveUp: true),
        new(Key.Escape, Screen.Arena, AsksToGiveUp: false),
        new(Key.Escape, Screen.Arena, AsksToGiveUp: true),
        new(Key.Enter, Screen.Result, FightOutcome.GaveUp),
        new(Key.Down, Screen.Result),
        new(Key.Enter, Screen.MainMenu),
        new(Key.Down, Screen.MainMenu),
        new(Key.Down, Screen.MainMenu),
        new(Key.Down, Screen.MainMenu),
        new(Key.Enter, Screen.Exit),
    ];

    private ScreenRouter? _router;

    private SettingsSteps? _settings;

    private MusicSteps? _music;

    private SubViewport? _screen;

    private bool _picked;

    private int _loadoutVisits;

    public override async void _Ready()
    {
        var passed = await RunSteps();
        GD.Print(passed ? "Shell flow check passed." : "Shell flow check FAILED.");
        if (!passed)
        {
            GetTree().Quit(1);
            return;
        }

        // The last step chose Exit: the game stops its music and quits itself a moment later (exit code 0). This
        // quit is only the fallback, so the check does not cut the game's quit short.
        await ToSignal(GetTree().CreateTimer(QuitFallbackSeconds), SceneTreeTimer.SignalName.Timeout);
        GetTree().Quit(0);
    }

    private async Task<bool> RunSteps()
    {
        var scene = GD.Load<PackedScene>(MainScenePath);
        _router = scene?.Instantiate() as ScreenRouter;
        if (_router is null)
        {
            GD.PushError($"{MainScenePath} did not load as a ScreenRouter.");
            return false;
        }

        _screen = CheckTools.AddGameViewport(this);
        _settings = new SettingsSteps(this, _screen, _router);
        _music = new MusicSteps(_router);
        if (!_settings.Prepare() || !_music.Prepare())
        {
            return false;
        }

        _screen.AddChild(_router);
        await CheckTools.WaitFrames(this, FramesBetweenSteps);
        if (!Expect(new ShellCheckStep(Key.None, Screen.MainMenu), 0) || !ExpectFocusCentered() || !_settings.ExpectAppliedAtStart() || !_music.Expect(Screen.MainMenu))
        {
            return false;
        }

        for (var index = 0; index < Steps.Length; index++)
        {
            var step = Steps[index];
            var leftSettings = _router.State.Screen == Screen.Settings;
            if (step.Key == Key.None && step.Outcome is { } outcome)
            {
                await DecideTheFight(outcome);
            }
            else
            {
                CheckTools.PressAndRelease(_screen, step.Key);
            }

            if (!Expect(step, index + 1) || !_music.Expect(step.Expected))
            {
                return false;
            }

            if (step.AsksToGiveUp is { } asks && !ExpectTheQuestion(asks))
            {
                return false;
            }

            if (step.Expected == Screen.Result && step.Outcome is { } ended && !await ExpectTheReport(ended))
            {
                return false;
            }

            if (step.Expected == Screen.About && !await ExpectAboutText())
            {
                return false;
            }

            if (step.Expected == Screen.Settings && !await _settings.ExpectScreenWorks())
            {
                return false;
            }

            if (leftSettings && !_settings.ExpectSaved())
            {
                return false;
            }

            if (step.Expected == Screen.Loadout && !_picked && !PickTheBeam())
            {
                return false;
            }

            if (step.Expected == Screen.Loadout && ++_loadoutVisits == FightPickVisit && !PickTheFight())
            {
                return false;
            }

            if (step.Expected == Screen.Loadout && !await ExpectThePreview())
            {
                return false;
            }

            if (step.Expected == Screen.Arena && !(ExpectArmedWithTheLoadout() && ExpectThePickedFight()))
            {
                return false;
            }

            await CheckTools.WaitFrames(this, FramesBetweenSteps);
        }

        return true;
    }

    /// <summary>
    /// Breaks every drone (won), lets the practice turret's gun take the whole hull in one hit (lost) or opens the portal
    /// with the ship at rest in it (fled, once it charged), then waits until the arena hands over to the result screen.
    /// </summary>
    private async Task DecideTheFight(FightOutcome outcome)
    {
        var fight = _router!.GetChildren().OfType<ArenaScreen>().FirstOrDefault()?.GetNodeOrNull<FightNode>("Fight");
        fight?.Change(state => outcome switch
        {
            FightOutcome.Lost => TurretKills(state),
            FightOutcome.Fled => InTheOpenPortal(state),
            _ => state with { Targets = [.. state.Targets.Select(target => target.Damaged(target.Hull))] },
        });
        var start = Time.GetTicksMsec();
        while (_router.State.Screen == Screen.Arena && Time.GetTicksMsec() - start < MaxEndWaitMilliseconds)
        {
            await CheckTools.WaitFrames(this, 1);
        }

        GD.Print($"Fight decided as {outcome}: the arena ended it after {Time.GetTicksMsec() - start} ms.");
    }

    /// <summary>The portal open and the ship at rest in its middle; the fight's steps charge it from there.</summary>
    private static Fight InTheOpenPortal(Fight state)
    {
        if (state.Portal is not { } portal)
        {
            GD.PushError("Fled fight: arena.json has no portal.");
            return state;
        }

        return state with { Portal = portal with { Wait = 0 }, Ship = state.Ship with { Motion = new ShipState(portal.Shape.Center, Vec2.Zero, 0) } };
    }

    /// <summary>Esc asks whether to give the fight up and holds it (the tree pauses); a second Esc goes back to it.</summary>
    private bool ExpectTheQuestion(bool asks)
    {
        var arena = _router!.GetChildren().OfType<ArenaScreen>().FirstOrDefault();
        var shown = arena?.AsksToGiveUp ?? false;
        var held = GetTree().Paused;
        if (shown != asks || held != asks)
        {
            GD.PushError($"Arena: the give-up question is {(shown ? "shown" : "hidden")}, the tree {(held ? "paused" : "running")}; expected both {(asks ? "on" : "off")}.");
            return false;
        }

        GD.Print($"Arena: the give-up question is {(shown ? "shown and the fight held" : "gone and the fight runs")}.");
        if (asks)
        {
            CheckTools.SaveShot(_screen!, "give-up");
        }

        return true;
    }

    /// <summary>A hit from the training fight's practice turret for the whole hull, counted as a fight step counts it.</summary>
    private static Fight TurretKills(Fight state)
    {
        var shield = DataFiles.LoadShip().Value?.Shield;
        var turret = state.Targets.FirstOrDefault(target => target.GunData is not null);
        if (shield is null || turret is null)
        {
            GD.PushError("Lost fight: no ship data or no practice turret in the fight.");
            return state with { Ship = state.Ship with { Hull = 0 } };
        }

        var struck = state.Ship.Struck(state.Ship.Hull, state.Ship.Motion.Position, shield, turret.Source(ShipAttack.Gun));
        return state with { Ship = struck.Ship, Damage = state.Damage.Add(struck.Hit) };
    }

    /// <summary>
    /// The result screen shows the fight's report: every target down after a win, the practice turret's gun as the
    /// killing blow and in the damage table after the loss, the time and kills after every fight, and below them the
    /// seed after a random fight only.
    /// </summary>
    private async Task<bool> ExpectTheReport(FightOutcome outcome)
    {
        await CheckTools.WaitFrames(this, 1);
        var panel = _router!.FindChild(ResultPanel.NodeName, true, false) as ResultPanel;
        if (panel?.Report is not { } report)
        {
            GD.PushError($"Result after {outcome}: the screen shows no fight report.");
            return false;
        }

        var turret = new DamageSource(RosterShip.Turret, null, ShipAttack.Gun);
        var turretGun = ScreenTexts.SourceName(turret);
        var shown = string.Join(" | ", panel.Lines);
        var seedShown = _router.Seed is { } seed ? panel.Lines.Count > 1 && panel.Lines[1] == ScreenTexts.Seed(seed) : !panel.Lines.Any(line => line.Contains("seed"));
        var seedOk = seedShown && (_router.Seed is not null) == (_router.FightId == PickedFight);
        var ok = seedOk && report.Outcome == outcome && panel.Lines.Count > 0 && panel.Lines[0] == ScreenTexts.FightSummary(report) && outcome switch
        {
            FightOutcome.Won => report.Kills == report.Targets && report.KillingBlow is null,
            FightOutcome.Lost => panel.Lines.Contains(ScreenTexts.KillingBlow(turret)) && panel.Lines.Contains(turretGun),
            _ => report.KillingBlow is null,
        };
        if (!ok)
        {
            GD.PushError($"Result after {outcome}: the report is {report.Outcome}, {report.Kills} of {report.Targets} kills; the screen shows {shown}.");
            return false;
        }

        GD.Print($"Result after {outcome}: {shown}.");
        CheckTools.SaveShot(_screen!, $"result-{outcome.ToString().ToLowerInvariant()}");
        return true;
    }

    private bool Expect(ShellCheckStep step, int number)
    {
        var state = _router!.State;
        var outcomeOk = step.Outcome is null || state.LastOutcome == step.Outcome;
        if (state.Screen == step.Expected && outcomeOk)
        {
            GD.Print($"Step {number} ({step.Key}): {state.Screen} as expected.");
            return true;
        }

        GD.PushError($"Step {number} ({step.Key}): expected {step.Expected} {step.Outcome}, got {state.Screen} {state.LastOutcome}.");
        return false;
    }

    private async Task<bool> ExpectAboutText()
    {
        await CheckTools.WaitFrames(this, 1);
        var about = _router!.GetChildren().OfType<AboutScreen>().FirstOrDefault();
        if (about is null)
        {
            GD.PushError("About: the router shows no AboutScreen.");
            return false;
        }

        string[] expected = [$"{LegalTexts.ProductName} {ProductVersion.Current}", LegalTexts.Privacy, "Apache License", LegalTexts.Credits, "Godot Engine", LegalTexts.ThirdPartyFileName];
        var missing = expected.Where(part => !about.Text.Contains(part, StringComparison.Ordinal)).ToList();
        if (missing.Count > 0)
        {
            GD.PushError($"About: text lacks {string.Join(", ", missing)}.");
            return false;
        }

        GD.Print($"About: shows version {ProductVersion.Current}, privacy statement, licenses and credits ({about.Text.Length} characters).");
        return await ExpectPageDownScrolls(about);
    }

    private async Task<bool> ExpectPageDownScrolls(AboutScreen about)
    {
        var before = about.ScrollPosition;
        CheckTools.PressAndRelease(_screen!, Key.Pagedown);
        await CheckTools.WaitFrames(this, 1);
        if (about.ScrollPosition <= before)
        {
            GD.PushError($"About: Page Down did not scroll (position {before} before, {about.ScrollPosition} after).");
            return false;
        }

        GD.Print($"About: Page Down scrolled from {before:0} to {about.ScrollPosition:0}.");
        return true;
    }

    private bool PickTheBeam()
    {
        if (_router!.FindChild(LoadoutPanel.NodeName, true, false) is not LoadoutPanel panel)
        {
            GD.PushError("Loadout: the screen shows no slot rows.");
            return false;
        }

        if (!ExpectTheHullPicker(panel))
        {
            return false;
        }

        panel.Pick(0, PickedWeapon);
        _picked = true;
        var slots = _router.Loadout?.Slots ?? [];
        if (slots.Count == 0 || slots[0] != PickedWeapon)
        {
            GD.PushError($"Loadout: slot 1 holds {string.Join(", ", slots)} after picking {PickedWeapon}.");
            return false;
        }

        GD.Print($"Loadout: picked {PickedWeapon} for slot 1, the loadout is {string.Join(", ", slots)}.");
        return true;
    }

    /// <summary>The session screen offers a hull picker only when hulls.json has more than one hull.</summary>
    private static bool ExpectTheHullPicker(LoadoutPanel panel)
    {
        var hullCount = DataFiles.LoadHulls().Value?.Hulls.Count ?? 0;
        var shown = panel.FindChild(LoadoutPanel.HullPickerName, true, false) is not null;
        if (hullCount == 0 || shown != hullCount > 1)
        {
            GD.PushError($"Loadout: {hullCount} hulls in the data, the hull picker is {(shown ? "shown" : "hidden")}.");
            return false;
        }

        GD.Print($"Loadout: {hullCount} hulls in the data, the hull picker is {(shown ? "shown" : "hidden")}.");
        return true;
    }

    private bool PickTheFight()
    {
        if (_router!.FindChild(LoadoutPanel.NodeName, true, false) is not LoadoutPanel panel)
        {
            GD.PushError("Loadout: the screen shows no fight list.");
            return false;
        }

        panel.PickFight(PickedFight);
        if (_router.FightId != PickedFight)
        {
            GD.PushError($"Loadout: the fight is {_router.FightId ?? "the first"} after picking {PickedFight}.");
            return false;
        }

        GD.Print($"Loadout: picked the {PickedFight} fight.");
        return true;
    }

    /// <summary>
    /// The preview shows the picked fight's ships: before the pick the training fight's drones and turret, from the pick
    /// on (a Refit included) the random fight's enemy kinds, each "up to" its most. The router keeps the picked fight and
    /// weapon across the screens.
    /// </summary>
    private async Task<bool> ExpectThePreview()
    {
        await CheckTools.WaitFrames(this, 1);
        var shown = (_router!.FindChild(EnemyPreview.NodeName, true, false) as EnemyPreview)?.Shown ?? [];
        var picked = _loadoutVisits >= FightPickVisit;
        var expected = picked
            ? shown.Count > 0 && shown.All(line => line.Kind is not null && line.UpTo)
            : shown.Count > 0 && shown.All(line => line.Kind is null);
        var kept = _router.FightId == (picked ? PickedFight : FirstFight) && _router.Loadout?.Slots[0] == PickedWeapon;
        var described = string.Join(", ", shown.Select(line => $"{ScreenTexts.RosterName(line)} {ScreenTexts.RosterCount(line)}"));
        if (!expected || !kept)
        {
            GD.PushError($"Loadout visit {_loadoutVisits}: fight {_router.FightId}, slot 1 {_router.Loadout?.Slots[0]}, the preview shows {described}.");
            return false;
        }

        GD.Print($"Loadout visit {_loadoutVisits}: fight {_router.FightId}, the preview shows {described}.");
        CheckTools.SaveShot(_screen!, $"loadout-{_loadoutVisits}");
        return true;
    }

    /// <summary>The training fight holds only drones; the picked enemy fight holds an enemy.</summary>
    private bool ExpectThePickedFight()
    {
        var fight = _router!.GetChildren().OfType<ArenaScreen>().FirstOrDefault()?.GetNodeOrNull<FightNode>("Fight");
        var targets = fight?.State?.Targets ?? [];
        var enemies = targets.OfType<Enemy>().Count();
        var expectsEnemy = _router.FightId == PickedFight;
        if (targets.Count == 0 || (enemies > 0) != expectsEnemy)
        {
            GD.PushError($"Arena: fight {_router.FightId ?? "the first"} holds {targets.Count} targets, {enemies} of them enemies.");
            return false;
        }

        GD.Print($"Arena: fight {_router.FightId ?? "the first"} holds {targets.Count} targets, {enemies} of them enemies.");
        return true;
    }

    private bool ExpectArmedWithTheLoadout()
    {
        var fight = _router!.GetChildren().OfType<ArenaScreen>().FirstOrDefault()?.GetNodeOrNull<FightNode>("Fight");
        var armed = fight?.State?.Armament.Slots.Select(slot => slot.Weapon.Id).ToList() ?? [];
        var expected = _router.Loadout?.Slots ?? [];
        if (!_picked || !armed.SequenceEqual(expected))
        {
            GD.PushError($"Arena: armed with {string.Join(", ", armed)}, the loadout is {string.Join(", ", expected)}.");
            return false;
        }

        GD.Print($"Arena: armed with the loadout ({string.Join(", ", armed)}).");
        return true;
    }

    private bool ExpectFocusCentered()
    {
        var focused = _screen!.GuiGetFocusOwner();
        if (focused is null)
        {
            GD.PushError("Layout: no control has keyboard focus on the main menu.");
            return false;
        }

        var centerX = focused.GetGlobalRect().GetCenter().X;
        var viewportCenterX = _screen.GetVisibleRect().GetCenter().X;
        if (Mathf.Abs(centerX - viewportCenterX) > CenterTolerance)
        {
            GD.PushError($"Layout: focused button is centered at x={centerX}, the window at x={viewportCenterX}.");
            return false;
        }

        GD.Print("Layout: main menu buttons are centered.");
        return true;
    }

}
