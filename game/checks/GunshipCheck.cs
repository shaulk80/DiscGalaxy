using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the Brakk gunship fight, run headless by scripts/build.ps1: the arena is set up with that fight of
/// fights.json, as the loadout screen's fight list does, and the ship waits at its start. The fight must hold one
/// enemy with a front shield; it must come in, wind up its gun and fire at the ship. Then the mouse is kept on the
/// gunship with the left button held, so the first slot's rounds meet it from the front: they must reach it and stop
/// on its shield, leaving its hull whole. Its wind-up, its round and the hits on its shield must ask for their sounds
/// (the heavy gun's, a shield hit's). Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class GunshipCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string GunshipFight = "brakk-gunship";

    private const int WarmupFrames = 10;

    /// <summary>Upper limit for the gunship to come in, wind up and fire: 20 s.</summary>
    private const int MaxApproachFrames = 1200;

    /// <summary>How long the rounds are fired into its front: 2 s.</summary>
    private const int FireFrames = 120;

    /// <summary>
    /// A round this far past the radius of the gunship's front shield has reached the shield, which stops it within the
    /// next frame.
    /// </summary>
    private const double ReachedMargin = 52;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Gunship check passed." : "Gunship check FAILED.");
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

        arena.Setup(null, GunshipFight);
        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var targets = fight.State?.Targets ?? [];
        var shielded = targets.Count == 1 && targets[0] is Enemy { Kind.FrontShield: not null };
        if (!CheckTools.Report(shielded, $"The {GunshipFight} fight holds {targets.Count} target(s); it must be one enemy with a front shield."))
        {
            return false;
        }

        var sounds = new SoundsAsked(fight);
        return await ItComesInWindsUpAndFires(fight)
            && sounds.Report("its wind-up and round", FightSounds.HeavyWindUp, FightSounds.HeavyGun)
            && await RoundsFromTheFrontStopOnItsShield(fight)
            && sounds.Report("rounds on its shield", FightSounds.ShieldHit);
    }

    private static Enemy Gunship(FightNode fight)
    {
        return (Enemy)fight.State!.Targets[0];
    }

    private async Task<bool> ItComesInWindsUpAndFires(FightNode fight)
    {
        var glowSeen = false;
        var roundSeen = false;
        var frames = 0;
        while (frames < MaxApproachFrames && !(glowSeen && roundSeen))
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            glowSeen |= Gunship(fight).WindUpFraction > 0;
            roundSeen |= fight.State!.HostileRounds.Count > 0;
            frames++;
        }

        var distance = (Gunship(fight).Position - fight.Current.Motion.Position).Length;
        return CheckTools.Report(glowSeen && roundSeen, $"In {frames} frames the gunship came to {distance:0} px: wind-up {(glowSeen ? "seen" : "missing")}, its round {(roundSeen ? "seen" : "missing")}.");
    }

    private async Task<bool> RoundsFromTheFrontStopOnItsShield(FightNode fight)
    {
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        var reached = false;
        var reachedDistance = Gunship(fight).Kind.FrontShield!.Radius + ReachedMargin;
        for (var frame = 0; frame < FireFrames; frame++)
        {
            await CheckTools.AimAt(this, _screen!, () => Gunship(fight).Position, 1);
            var gunship = Gunship(fight).Position;
            reached |= fight.State!.Rounds.Any(round => (round.Position - gunship).Length < reachedDistance);
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var enemy = Gunship(fight);
        var whole = enemy.Hull == enemy.FullHull;
        return CheckTools.Report(reached && whole, $"Left button held on the gunship's front for {FireFrames} frames: rounds {(reached ? "reached it" : "did not reach it")}, its hull {enemy.Hull:0}/{enemy.FullHull:0}.");
    }
}
