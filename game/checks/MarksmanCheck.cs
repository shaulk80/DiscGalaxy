using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the Skarn marksman's fight (decision 0060), run headless by scripts/build.ps1: the arena is set up with that
/// fight of fights.json, as the loadout screen's fight list does, and the ship waits at its start. The marksman must mark a
/// spot, land on it, warn and hit the still ship; the mark, the landing, the warning, the shot and the hit must ask for their sounds. Then it is
/// put beside the ship with a mark of its own choice: a dart at the screen's edge must point to a mark out of view, none to
/// one in view, and none in the tactical pause. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class MarksmanCheck : Node
{
    private const string MarksmanFight = "skarn-marksman";

    private const string PointersPath = "Hud/Teleports";

    /// <summary>Upper limit for the marksman to recharge, jump and hit: 15 s.</summary>
    private const int MaxFrames = 900;

    /// <summary>Frames for the HUD to draw what the fight shows.</summary>
    private const int HudFrames = 3;

    /// <summary>Pixels from the ship to a mark above it that is out of view (the view is 720 px high), and to one in view.</summary>
    private const double OutOfView = 700;

    private const double InView = 250;

    /// <summary>Frames between two screenshots, taken only when a folder for them is given.</summary>
    private const int ShotEvery = 12;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        // The check runs on while the tree is paused, as the arena root does.
        ProcessMode = ProcessModeEnum.Always;
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Marksman check passed." : "Marksman check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var check = await HullCheckFight.Start(this, _screen!, CheckTools.BalancedHull, fightId: MarksmanFight);
        var pointers = check?.Fight.GetParent()?.GetNodeOrNull<TeleportPointers>(PointersPath);
        var kind = check?.Fight.State?.Targets is [Enemy enemy] ? enemy.Kind : null;
        var teleport = kind?.Phases.Select(phase => phase.Teleport).FirstOrDefault(part => part is not null);
        if (check is null || pointers is null || kind?.Gun is not { WindUpSound: { } windUp, Sound: { } shot } gun || teleport is not { Sound: { } sound, JumpSound: { } jumpSound })
        {
            return CheckTools.Report(false, $"The {MarksmanFight} fight must hold one enemy with a gun and a teleport that name their sounds, and the arena {PointersPath}.");
        }

        return await ItLandsOnItsMarkAndHits(check.Fight, gun)
            && check.Sounds.Report("its mark, its landing, its shot and its hit", sound, jumpSound, windUp, shot, FightSounds.ShipHullHit)
            && await AMarkOutOfViewHasADart(check.Fight, teleport, pointers);
    }

    private async Task<bool> ItLandsOnItsMarkAndHits(FightNode fight, GunParameters gun)
    {
        var full = fight.Current.Hull;
        Vec2? spot = null;
        var landed = false;
        var warned = false;
        var frames = 0;
        while (frames < MaxFrames && fight.Current.Hull == full)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            var marksman = (Enemy)fight.State!.Targets[0];
            landed |= spot is { } marked && marksman.Mark is null && marksman.Position == marked;
            warned |= landed && marksman.WindUpFraction > 0;
            spot = marksman.Mark?.Shape.Center ?? spot;
            frames++;
            if (spot is not null && frames % ShotEvery == 0)
            {
                CheckTools.SaveShot(_screen!, $"marksman-{frames}");
            }
        }

        var lost = full - fight.Current.Hull;
        var passed = landed && warned && lost == gun.Damage;
        return CheckTools.Report(passed, $"In {frames} frames: {(spot is null ? "no mark" : "a mark")}, {(landed ? "landed on it" : "never landed on it")}, {(warned ? "warned" : "no warning")}, {lost} hull lost.");
    }

    private async Task<bool> AMarkOutOfViewHasADart(FightNode fight, TeleportPart teleport, TeleportPointers pointers)
    {
        var outOfView = await Darts(fight, teleport, pointers, OutOfView, "marksman-dart");
        PressPause();
        await CheckTools.WaitFrames(this, HudFrames);
        var paused = pointers.Pointing;
        CheckTools.SaveShot(_screen!, "marksman-pause");
        PressPause();
        await CheckTools.WaitFrames(this, HudFrames);
        var inView = await Darts(fight, teleport, pointers, InView, "marksman-mark");
        return CheckTools.Report(outOfView == 1 && paused == 0 && inView == 0, $"Darts at the screen's edge: {outOfView} for a mark out of view (expected 1), {paused} in the pause and {inView} for one in view (expected 0).");
    }

    /// <summary>How many darts there are for a mark that far above the ship.</summary>
    private async Task<int> Darts(FightNode fight, TeleportPart teleport, TeleportPointers pointers, double distance, string shot)
    {
        fight.Place(new ShipState(Vec2.Zero, Vec2.Zero, 0));
        fight.Change(state =>
        {
            var marksman = (Enemy)state.Targets[0];
            var index = marksman.Kind.Phases.ToList().FindIndex(phase => phase.Teleport is not null);
            var marking = new PhaseState(index, teleport.MarkSeconds / 2, Jump: new JumpState(new Vec2(0, -distance), teleport.MarkSeconds));
            return state with { Targets = [marksman with { Motion = new ShipState(new Vec2(300, 0), Vec2.Zero, System.Math.PI), Gun = default, Phase = marking }], HostileRounds = [] };
        });
        await CheckTools.WaitFrames(this, HudFrames);
        CheckTools.SaveShot(_screen!, shot);
        return pointers.Pointing;
    }

    private void PressPause()
    {
        CheckTools.PressAndRelease(_screen!, Key.Space);
    }
}
