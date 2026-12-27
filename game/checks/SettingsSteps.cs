using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// The Settings part of the shell flow check. Before the game starts it saves known volumes into a file of its own
/// (never the player's), then checks that the buses start at them; on the first visit to the Settings screen it turns
/// the Effects volume down with the keys and checks the bus at once, picks another value of each gameplay option (decision
/// 0065), and checks that leaving the screen saved it all; on the second visit it checks that the rows kept the changes
/// and moves the focus to the Back button. Every fight must run with the changed settings. Run in a window with
/// "-- --shots=&lt;folder&gt;", it saves the screen after the change as settings.png there.
/// </summary>
public sealed class SettingsSteps
{
    /// <summary>The check's own settings file; the player's is user://settings.json.</summary>
    public const string CheckPath = "user://checks/settings.json";

    private static readonly PlayerSettings Saved = new(80, 60, 40);

    /// <summary>Two presses of Left take the Effects volume two slider steps down.</summary>
    private static readonly PlayerSettings Quieter = Saved.WithVolume(VolumeChannel.Effects, 50);

    /// <summary>
    /// Down past the Music slider, then through the gameplay options: drift to toggle, hull bars two values on, the
    /// legend shown (a second Right stays at the end), the camera lead off.
    /// </summary>
    private static readonly Key[] OptionKeys =
    [
        Key.Down, Key.Down, Key.Right,
        Key.Down, Key.Right, Key.Right,
        Key.Down, Key.Right, Key.Right,
        Key.Down, Key.Right,
    ];

    private static readonly PlayerSettings Changed = Quieter with
    {
        DriftToggle = true,
        HullBars = HullBarChoice.Player,
        ShowLegend = true,
        CameraLead = false,
    };

    /// <summary>From the first slider down past two sliders and four options to the Back button.</summary>
    private const int RowsToBack = 7;

    private const float DecibelTolerance = 0.01f;

    private readonly Node _host;

    private readonly SubViewport _screen;

    private readonly ScreenRouter _router;

    private int _visits;

    public SettingsSteps(Node host, SubViewport screen, ScreenRouter router)
    {
        _host = host;
        _screen = screen;
        _router = router;
    }

    /// <summary>Saves the check's file and points the router to it; call it before the router enters the tree.</summary>
    public bool Prepare()
    {
        var saved = SettingsFile.Save(CheckPath, Saved);
        _router.SettingsPath = CheckPath;
        return CheckTools.Report(saved.IsSuccess, $"Settings: the check's file {CheckPath} is written ({saved.Error ?? Saved.ToString()}).");
    }

    /// <summary>The buses play at the saved volumes from the start, before the Settings screen was opened.</summary>
    public bool ExpectAppliedAtStart()
    {
        return ExpectSettings(Saved, "at start");
    }

    public async Task<bool> ExpectScreenWorks()
    {
        await CheckTools.WaitFrames(_host, 1);
        _visits++;
        return _visits == 1 ? await TurnTheEffectsDown() && await ChangeTheOptions() : await FocusTheBackButton();
    }

    /// <summary>After the Settings screen was left: its file holds the changes.</summary>
    public bool ExpectSaved()
    {
        var loaded = SettingsFile.Load(CheckPath);
        return CheckTools.Report(loaded.Value == Changed, $"Settings: leaving the screen saved {loaded.Value?.ToString() ?? loaded.Error}, expected {Changed}.");
    }

    private async Task<bool> TurnTheEffectsDown()
    {
        if (!ExpectFocusOn(VolumeChannel.Master))
        {
            return false;
        }

        await Press([Key.Down, Key.Left, Key.Left]);
        return ExpectFocusOn(VolumeChannel.Effects) && ExpectSettings(Quieter, "after Down, Left, Left");
    }

    private async Task<bool> ChangeTheOptions()
    {
        await Press(OptionKeys);
        CheckTools.SaveShot(_screen, "settings");
        return ExpectSettings(Changed, "after the keys through the gameplay options");
    }

    private async Task Press(Key[] keys)
    {
        foreach (var key in keys)
        {
            CheckTools.PressAndRelease(_screen, key);
            await CheckTools.WaitFrames(_host, 1);
        }
    }

    /// <summary>The fight on the screen runs with the settings as changed.</summary>
    public bool ExpectInTheFight()
    {
        var arena = _router.GetChildren().OfType<ArenaScreen>().FirstOrDefault();
        return CheckTools.Report(arena?.Settings == Changed, $"Settings: the fight runs with {arena?.Settings}, expected {Changed}.");
    }

    /// <summary>The mouse picks a value directly, and its row takes the focus.</summary>
    private async Task<bool> ClickPicksHullBars(HullBarChoice choice)
    {
        var row = _router.FindChild(GameplayRows.HullBarsRow, true, false) as ChoiceRow;
        if (row is null)
        {
            return CheckTools.Report(false, "Settings: the screen has no hull bars row.");
        }

        await CheckTools.Click(_host, _screen, row.Buttons[(int)choice]);
        return CheckTools.Report(
            _router.Settings.HullBars == choice && row.Current == (int)choice && row.HasFocus(),
            $"Settings: a click on {choice} sets the hull bars to {_router.Settings.HullBars}, the row {(row.HasFocus() ? "has" : "lacks")} the focus.");
    }

    /// <summary>The value each option's row shows, by its place in the row.</summary>
    private bool ExpectOptionsShown()
    {
        (string Row, int Index)[] expected = [(GameplayRows.DriftRow, 1), (GameplayRows.HullBarsRow, 2), (GameplayRows.LegendRow, 1), (GameplayRows.CameraRow, 1)];
        var shown = expected.Select(option => (_router.FindChild(option.Row, true, false) as ChoiceRow)?.Current ?? -1).ToList();
        return CheckTools.Report(shown.SequenceEqual(expected.Select(option => option.Index)), $"Settings: on the second visit the options' rows show values {string.Join(", ", shown)}.");
    }

    private async Task<bool> FocusTheBackButton()
    {
        var row = _router.FindChild($"{VolumeChannel.Effects}Volume", true, false) as VolumeRow;
        var shown = (int)(row?.Slider.Value ?? -1);
        if (!CheckTools.Report(shown == Changed.EffectsVolume, $"Settings: on the second visit the Effects slider shows {shown}, expected {Changed.EffectsVolume}.")
            || !ExpectOptionsShown()
            || !await ClickPicksHullBars(HullBarChoice.Enemies)
            || !await ClickPicksHullBars(Changed.HullBars))
        {
            return false;
        }

        row!.Slider.GrabFocus();
        await Press([Key.Up]);
        await Press([.. Enumerable.Repeat(Key.Down, RowsToBack)]);

        var focused = _screen.GuiGetFocusOwner();
        return CheckTools.Report(focused is Button, $"Settings: {RowsToBack} presses of Down from the first slider focus {focused?.Name}, expected the Back button.");
    }

    private bool ExpectFocusOn(VolumeChannel channel)
    {
        var focused = _screen.GuiGetFocusOwner();
        var row = focused?.GetParent() as VolumeRow;
        return CheckTools.Report(row?.Name == $"{channel}Volume", $"Settings: the focus is on {row?.Name ?? focused?.Name ?? "nothing"}, expected the {channel} slider.");
    }

    private bool ExpectSettings(PlayerSettings expected, string when)
    {
        var passed = _router.Settings == expected;
        foreach (var channel in System.Enum.GetValues<VolumeChannel>())
        {
            var index = AudioServer.GetBusIndex(AudioBuses.NameOf(channel));
            var actual = AudioServer.GetBusVolumeDb(index);
            var wanted = (float)VolumeCurve.Decibels(expected.Volume(channel));
            passed &= Mathf.Abs(actual - wanted) < DecibelTolerance;
            GD.Print($"Settings {when}: the {AudioBuses.NameOf(channel)} bus is at {actual:0.00} dB, expected {wanted:0.00} dB.");
        }

        return CheckTools.Report(passed, $"Settings {when}: the router holds {_router.Settings}, expected {expected}, and the buses match.");
    }
}
