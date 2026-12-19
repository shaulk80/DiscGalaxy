using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the Rustborn raider fight, run headless by scripts/build.ps1: the arena is set up with that fight of
/// fights.json, as the loadout screen's fight list does, and the ship waits at its start. The fight must hold one
/// enemy that rushes in to strike; it must signal (its nose glows), rush in and strike the ship at point-blank range, which loses hull, then retreat;
/// the signal, the strike and the hit on the ship's hull must ask for their sounds. Then the
/// check takes hull off it, and left alone it must repair part of that, but not all. Exit code 0 on success. Not
/// exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class RaiderCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string RaiderFight = "rustborn-raider";

    private const int WarmupFrames = 10;

    /// <summary>Upper limit for the raider to come in, signal, rush and strike: 20 s.</summary>
    private const int MaxStrikeFrames = 1200;

    /// <summary>Upper limit for the retreat to start after the strike: 3 s.</summary>
    private const int MaxRetreatFrames = 180;

    /// <summary>How much hull the check takes off the raider.</summary>
    private const double CheckDamage = 30;

    /// <summary>How long the raider is left alone to repair: 8 s, past its delay.</summary>
    private const int RepairFrames = 480;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Raider check passed." : "Raider check FAILED.");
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

        arena.Setup(null, RaiderFight);
        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var targets = fight.State?.Targets ?? [];
        var raiding = targets.Count == 1 && targets[0] is Enemy { Kind.StrikeRadius: not null };
        if (!CheckTools.Report(raiding, $"The {RaiderFight} fight holds {targets.Count} target(s); it must be one enemy that rushes in to strike."))
        {
            return false;
        }

        var sounds = new SoundsAsked(fight);
        return await ItSignalsRushesAndStrikes(fight)
            && sounds.Report("its signal and strike", FightSounds.RaiderSignal, FightSounds.Strike, FightSounds.ShipHullHit)
            && await ItRetreats(fight)
            && await ItRepairsPartOfTheDamage(fight);
    }

    private static Enemy Raider(FightNode fight)
    {
        return (Enemy)fight.State!.Targets[0];
    }

    private async Task<bool> ItSignalsRushesAndStrikes(FightNode fight)
    {
        var full = fight.Current.Hull;
        var glowSeen = false;
        var frames = 0;
        while (frames < MaxStrikeFrames && fight.Current.Hull == full)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            glowSeen |= Raider(fight).WindUpFraction > 0;
            frames++;
        }

        var struck = fight.Current.Hull < full;
        return CheckTools.Report(glowSeen && struck, $"In {frames} frames: signal {(glowSeen ? "seen" : "missing")}, ship hull {fight.Current.Hull:0}/{full:0}.");
    }

    private async Task<bool> ItRetreats(FightNode fight)
    {
        var frames = 0;
        while (frames < MaxRetreatFrames && Raider(fight).CurrentPhase?.Retreat is null)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            frames++;
        }

        var phase = Raider(fight).CurrentPhase;
        return CheckTools.Report(phase?.Retreat is not null, $"{frames} frames after the strike it is in its {phase?.Name} phase; it must retreat.");
    }

    private async Task<bool> ItRepairsPartOfTheDamage(FightNode fight)
    {
        fight.Change(state => state with { Targets = [state.Targets[0].Damaged(CheckDamage)] });
        var damaged = Raider(fight).Hull;
        var repairSeen = false;
        for (var frame = 0; frame < RepairFrames; frame++)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            repairSeen |= Raider(fight).Repairing;
        }

        var raider = Raider(fight);
        var partly = raider.Hull > damaged && raider.Hull < raider.FullHull;
        return CheckTools.Report(repairSeen && partly, $"Hit for {CheckDamage:0}, then left alone for {RepairFrames} frames: hull {damaged:0} -> {raider.Hull:0} of {raider.FullHull:0}; it must come back part of the way.");
    }
}
