using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// The Settings part of the shell flow check. Before the game starts it saves known volumes into a file of its own
/// (never the player's), then checks that the buses start at them; on the first visit to the Settings screen it turns
/// the Effects volume down with the keys and checks the bus at once, and that leaving the screen saved it; on the second
/// visit it checks that the slider kept the change and moves the focus to the Back button. Run in a window with
/// "-- --shots=&lt;folder&gt;", it saves the screen after the change as settings.png there.
/// </summary>
public sealed class SettingsSteps
{
    /// <summary>The check's own settings file; the player's is user://settings.json.</summary>
    public const string CheckPath = "user://checks/settings.json";

    private static readonly PlayerSettings Saved = new(80, 60, 40);

    /// <summary>Two presses of Left take the Effects volume two slider steps down.</summary>
    private static readonly PlayerSettings Changed = Saved.WithVolume(VolumeChannel.Effects, 50);

    private const float DecibelTolerance = 0.01f;

    private const string ShotsArgument = "--shots=";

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
        return _visits == 1 ? await TurnTheEffectsDown() : await FocusTheBackButton();
    }

    /// <summary>After the Settings screen was left: its file holds the changed volume.</summary>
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

        Key[] keys = [Key.Down, Key.Left, Key.Left];
        foreach (var key in keys)
        {
            CheckTools.PressAndRelease(_screen, key);
            await CheckTools.WaitFrames(_host, 1);
        }

        SaveShot();
        return ExpectFocusOn(VolumeChannel.Effects) && ExpectSettings(Changed, "after Down, Left, Left");
    }

    private void SaveShot()
    {
        var folder = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(ShotsArgument))?[ShotsArgument.Length..];
        var image = folder is null ? null : _screen.GetTexture().GetImage();
        if (folder is null || image is null || image.IsEmpty())
        {
            return;
        }

        var path = System.IO.Path.Combine(folder, "settings.png");
        var error = image.SavePng(path);
        CheckTools.Report(error == Error.Ok, $"Screenshot {path}: {error}.");
    }

    private async Task<bool> FocusTheBackButton()
    {
        var row = _router.FindChild($"{VolumeChannel.Effects}Volume", true, false) as VolumeRow;
        var shown = (int)(row?.Slider.Value ?? -1);
        if (!CheckTools.Report(shown == Changed.EffectsVolume, $"Settings: on the second visit the Effects slider shows {shown}, expected {Changed.EffectsVolume}."))
        {
            return false;
        }

        Key[] keys = [Key.Down, Key.Down, Key.Down];
        foreach (var key in keys)
        {
            CheckTools.PressAndRelease(_screen, key);
            await CheckTools.WaitFrames(_host, 1);
        }

        var focused = _screen.GuiGetFocusOwner();
        return CheckTools.Report(focused is Button, $"Settings: three presses of Down from the first slider focus {focused?.Name}, expected the Back button.");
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
