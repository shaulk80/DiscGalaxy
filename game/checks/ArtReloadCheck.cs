using System.Text.Json.Nodes;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the art files' reload key (decision 0049), run headless by scripts/build.ps1: the mortar's fight runs on a
/// copy of the art files, and is paused once a spot is marked. The check changes the marks' fill and the hostile shots'
/// color in the copy and presses F9: the new values must be in effect and the paused fight drawn again. Then it writes a
/// bad fill: the values in effect must stay and the screen must name the file and the value. Mended, the file must load
/// again. Run in a window with "-- --shots=&lt;folder&gt;", it saves the screen after each step. Exit code 0 on success.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class ArtReloadCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string MortarFight = "brakk-mortar";

    /// <summary>Upper limit for the mortar to come in and mark its first spot: 20 s.</summary>
    private const int MaxFrames = 1200;

    /// <summary>Frames a mark is left to grow before the pause, so both of its rings show.</summary>
    private const int GrowFrames = 30;

    /// <summary>Frames for a key press to be handled and drawn.</summary>
    private const int SettleFrames = 5;

    private const double NewFill = 0.61;

    private const double BadFill = 7;

    private static readonly Color NewGlow = new(0.25f, 1, 0.5f);

    private SubViewport? _screen;

    private CombatView? _combat;

    private ArtReloader? _reloader;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Art reload check passed." : "Art reload check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var folder = ArtFolderCopy.Make();
        if (!CheckTools.Report(folder.Value is not null, $"The art files are copied to {ArtFolderCopy.Folder} ({folder.Error ?? "ok"})."))
        {
            return false;
        }

        ArtStore.Folder = folder.Value!;
        return await AMarkedSpotIsPaused()
            && await NewValuesShowInThePausedFight()
            && await ABadFileKeepsTheOldValues()
            && await AMendedFileLoadsAgain();
    }

    private async Task<bool> AMarkedSpotIsPaused()
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || fight is null)
        {
            GD.PushError($"{ArenaScenePath} did not load as an arena screen with a Fight node.");
            return false;
        }

        arena.Setup(null, MortarFight);
        _screen!.AddChild(arena);
        _combat = arena.GetNodeOrNull<CombatView>("Combat");
        _reloader = arena.GetNodeOrNull<ArtReloader>("Hud/ArtReloader");
        if (!CheckTools.Report(_combat is not null && _reloader is not null, "The arena has its combat view and, run from the project folder, the art reload key."))
        {
            return false;
        }

        var marked = await CheckTools.WaitUntil(this, fight, MaxFrames, () => fight.State?.HostileShells.Count > 0);
        await CheckTools.WaitPhysicsFrames(this, GrowFrames);
        CheckTools.PressAndRelease(_screen, Key.Space);
        await CheckTools.WaitFrames(this, SettleFrames);
        CheckTools.SaveShot(_screen, "art-before");
        return CheckTools.Report(marked && fight.State is { Paused: true, HostileShells.Count: > 0 }, "A spot is marked and the fight is paused.");
    }

    private async Task<bool> NewValuesShowInThePausedFight()
    {
        JsonArray glow = [NewGlow.R, NewGlow.G, NewGlow.B];
        if (!Write("mortar.json", "mark", "fill", NewFill) || !Write("colors.json", "hostileShot", "glow", glow))
        {
            return false;
        }

        var draws = 0;
        void CountDraw() => draws++;
        _combat!.Draw += CountDraw;
        await CheckTools.WaitFrames(this, SettleFrames);
        var drawsBefore = draws;
        await PressReload("art-reloaded");
        _combat.Draw -= CountDraw;
        var inEffect = Fill == NewFill && ShotColors.Hostile.Glow.IsEqualApprox(NewGlow);
        return CheckTools.Report(
            inEffect && drawsBefore == 0 && draws > 0,
            $"After F9 the marks' fill is {Fill} and the hostile glow {ShotColors.Hostile.Glow}; the paused fight was drawn {drawsBefore} times before and {draws} after; the screen says '{_reloader!.Text}'.");
    }

    private async Task<bool> ABadFileKeepsTheOldValues()
    {
        if (!Write("mortar.json", "mark", "fill", BadFill))
        {
            return false;
        }

        await PressReload("art-bad-file");
        var text = _reloader!.Text;
        var named = text.Contains("mortar.json") && text.Contains("mark.fill");
        return CheckTools.Report(named && Fill == NewFill, $"With a fill of {BadFill} in the file it stays {Fill}; the screen says '{text}'.");
    }

    private async Task<bool> AMendedFileLoadsAgain()
    {
        var mended = NewFill / 2;
        if (!Write("mortar.json", "mark", "fill", mended))
        {
            return false;
        }

        await PressReload("art-mended");
        return CheckTools.Report(Fill == mended && !_reloader!.Text.Contains("mortar.json"), $"With the file mended the fill is {Fill}; the screen says '{_reloader!.Text}'.");
    }

    private static double Fill => ArtStore.Current.Mortar.Mark.Fill;

    private async Task PressReload(string shot)
    {
        CheckTools.PressAndRelease(_screen!, Key.F9);
        await CheckTools.WaitFrames(this, SettleFrames);
        CheckTools.SaveShot(_screen!, shot);
    }

    private static bool Write(string file, string group, string name, JsonNode value)
    {
        var written = ArtFolderCopy.Set(file, group, name, value);
        return written.IsSuccess || CheckTools.Report(false, written.Error!);
    }
}
