using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the tactical pause, run headless by scripts/build.ps1: in a fresh arena the ship flies with W, then
/// Space pauses the fight. While paused, with W and the left button held, nothing moves or fires, the scene tree is
/// paused and the overlay shows, with a mark on the player's ship giving its hull; T shows and hides the targets out of view (hidden at first); 2 and Alt+1 still
/// change the active set, as the HUD shows. Esc ends the pause
/// without leaving the fight, and the ship flies on; Space pauses and resumes again. Exit code 0 on success. Not
/// exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class PauseCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const int WarmupFrames = 10;

    private const int MoveFrames = 20;

    private SubViewport? _screen;

    private FlowAction? _requested;

    public override async void _Ready()
    {
        // The check runs on while the tree is paused, as the arena root does.
        ProcessMode = ProcessModeEnum.Always;
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        CheckTools.SetHeld(Key.W, false);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Pause check passed." : "Pause check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        var overlay = arena?.GetNodeOrNull<PauseOverlay>("Hud/Pause");
        var hud = arena?.GetNodeOrNull<WeaponsHudView>("Hud/Weapons");
        if (arena is null || fight is null || overlay is null || hud is null)
        {
            GD.PushError($"{ArenaScenePath} did not load with a Fight node, a pause overlay and a weapons HUD.");
            return false;
        }

        arena.ActionRequested += action => _requested = action;
        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        CheckTools.SetHeld(Key.W, true);
        await CheckTools.WaitPhysicsFrames(this, MoveFrames);

        return await SpaceFreezesTheFight(fight, overlay)
            && await TTogglesTheTargetsOutOfView(fight, overlay)
            && await WeaponKeysWorkInThePause(fight, hud)
            && await EscEndsThePauseOnly(fight, overlay)
            && await SpaceTogglesAgain(fight);
    }

    private async Task<bool> SpaceFreezesTheFight(FightNode fight, PauseOverlay overlay)
    {
        await PressAndSettle(Key.Space);
        var before = fight.State!;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.WaitPhysicsFrames(this, MoveFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);

        var after = fight.State!;
        var still = after.Ship.Motion.Position == before.Ship.Motion.Position && after.Seconds == before.Seconds && after.Rounds.Count == 0;
        var passed = after.Paused && GetTree().Paused && overlay.Visible && still;
        var shipMark = PauseTexts.ShipName(after.Ship.Hull, fight.HullPoints ?? 0);
        var marked = overlay.ShipMark == shipMark;
        return CheckTools.Report(passed, $"Space: fight paused {after.Paused}, tree paused {GetTree().Paused}, overlay shown {overlay.Visible}; with W and fire held for {MoveFrames} frames the ship {(still ? "stayed and nothing fired" : "moved or fired")}.")
            & CheckTools.Report(marked, $"The pause marks the ship: '{overlay.ShipMark ?? "no mark"}' (expected '{shipMark}').");
    }

    private async Task<bool> TTogglesTheTargetsOutOfView(FightNode fight, PauseOverlay overlay)
    {
        var atStart = overlay.ShowsOutOfView;
        await PressAndSettle(Key.T);
        var shown = overlay.ShowsOutOfView;
        await PressAndSettle(Key.T);
        var hidden = !overlay.ShowsOutOfView;
        var paused = fight.State!.Paused;
        var passed = !atStart && shown && hidden && paused;
        return CheckTools.Report(passed, $"T: targets out of view shown at the start {atStart}, after T {shown}, hidden after a second T {hidden}, still paused {paused}.");
    }

    private async Task<bool> WeaponKeysWorkInThePause(FightNode fight, WeaponsHudView hud)
    {
        await PressAndSettle(Key.Key2);
        var selected = fight.State!.Armament.Active;
        await PressAndSettle(Key.Key1, alt: true);
        var combined = fight.State!.Armament.Active;
        var passed = selected == new ActiveSlots(2) && combined == new ActiveSlots(3) && hud.ActiveShown == combined && fight.State.Paused;
        return CheckTools.Report(passed, $"In the pause: 2 left set {selected.Mask} (expected 2), Alt+1 left {combined.Mask} (expected 3), HUD shows {hud.ActiveShown.Mask}, still paused {fight.State.Paused}.");
    }

    private async Task<bool> EscEndsThePauseOnly(FightNode fight, PauseOverlay overlay)
    {
        await PressAndSettle(Key.Escape);
        var resumed = fight.State!;
        await CheckTools.WaitPhysicsFrames(this, MoveFrames);
        var moved = fight.State!.Ship.Motion.Position != resumed.Ship.Motion.Position;
        var passed = !resumed.Paused && !GetTree().Paused && !overlay.Visible && _requested is null && moved;
        return CheckTools.Report(passed, $"Esc: fight paused {resumed.Paused}, tree paused {GetTree().Paused}, overlay shown {overlay.Visible}, screen action {_requested?.ToString() ?? "none"}, ship {(moved ? "flies on" : "stands still")}.");
    }

    private async Task<bool> SpaceTogglesAgain(FightNode fight)
    {
        await PressAndSettle(Key.Space);
        var paused = fight.State!.Paused;
        await PressAndSettle(Key.Space);
        var resumed = !fight.State!.Paused && !GetTree().Paused;
        return CheckTools.Report(paused && resumed, $"Space twice: paused {paused}, then resumed {resumed}.");
    }

    /// <summary>Presses a key in the game's viewport, then lets the HUD catch up.</summary>
    private async Task PressAndSettle(Key key, bool alt = false)
    {
        CheckTools.PressAndRelease(_screen!, key, alt);
        await CheckTools.WaitFrames(this, 2);
    }
}
