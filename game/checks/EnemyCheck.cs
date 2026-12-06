using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of an enemy fight, run headless by scripts/build.ps1: the arena is set up with the pirate fight of
/// fights.json, as the loadout screen's fight list does, and the ship waits at its start. The pirate fighter must
/// fly toward it, glow at the nose and fire rounds at it. Then the mouse is kept on the fighter with the left button
/// held, and the first slot's rounds must break it and win the fight. Exit code 0 on success. Not exported
/// (export_presets.cfg excludes checks/).
/// </summary>
public partial class EnemyCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string PirateFight = "pirate";

    private const int WarmupFrames = 10;

    /// <summary>Pixels the fighter must have flown from its start.</summary>
    private const double MinFlight = 100;

    /// <summary>Upper limit for the fighter to come in and fire: 10 s.</summary>
    private const int MaxApproachFrames = 600;

    /// <summary>Upper limit for breaking the fighter: 10 s of fire.</summary>
    private const int MaxFireFrames = 600;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Enemy check passed." : "Enemy check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || fight is null)
        {
            GD.PushError($"{ArenaScenePath} did not load as an arena screen with a Fight node.");
            return false;
        }

        arena.Setup(null, PirateFight);
        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var index = fight.State?.Targets.ToList().FindIndex(target => target is Enemy) ?? -1;
        if (!CheckTools.Report(index >= 0, $"The {PirateFight} fight of fights.json holds an enemy (target {index})."))
        {
            return false;
        }

        return await TheFighterComesInAndFires(fight, index) && await RoundsBreakTheFighter(fight, index);
    }

    private async Task<bool> TheFighterComesInAndFires(FightNode fight, int index)
    {
        var start = fight.State!.Targets[index].Position;
        var glowSeen = false;
        var roundSeen = false;
        var frames = 0;
        while (frames < MaxApproachFrames && !(glowSeen && roundSeen))
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            var state = fight.State!;
            glowSeen |= state.Targets[index].WindUpFraction > 0;
            roundSeen |= state.HostileRounds.Count > 0;
            frames++;
        }

        var flown = (fight.State!.Targets[index].Position - start).Length;
        var passed = flown >= MinFlight && glowSeen && roundSeen;
        return CheckTools.Report(passed, $"The fighter flew {flown:0} px in {frames} frames, nose glow {(glowSeen ? "seen" : "missing")}, its rounds {(roundSeen ? "seen" : "missing")}.");
    }

    private async Task<bool> RoundsBreakTheFighter(FightNode fight, int index)
    {
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        var frames = 0;
        var roundSeen = false;
        while (frames < MaxFireFrames && !fight.State!.Targets[index].IsBroken && !fight.Current.IsDestroyed)
        {
            await CheckTools.AimAt(this, _screen!, () => fight.State!.Targets[index].Position, 1);
            roundSeen |= fight.State!.Rounds.Count > 0;
            frames++;
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var state = fight.State!;
        var passed = roundSeen && state.Targets[index].IsBroken && state.Outcome == FightOutcome.Won;
        return CheckTools.Report(passed, $"Left button held on the fighter: rounds {(roundSeen ? "seen" : "missing")}, broken after {frames} frames, outcome {state.Outcome?.ToString() ?? "none"}, hull {fight.Current.Hull:0} left.");
    }
}
