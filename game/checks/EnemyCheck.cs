using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the pirate swarm fight, run headless by scripts/build.ps1: the arena is set up with that fight of
/// fights.json, as the loadout screen's fight list does, and the ship waits at its start. The fight must hold as
/// many fighters as fights.json places; they must fly toward the ship, glow at the nose and fire rounds at it. Then
/// the mouse is kept ahead of the nearest fighter, where a round would meet it, with the left button held: the first slot's rounds must break one, and
/// meanwhile the swarm must swing out to its bearings for a new pass. Exit code 0 on success. Not exported
/// (export_presets.cfg excludes checks/).
/// </summary>
public partial class EnemyCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string SwarmFight = "pirate-swarm";

    private const int WarmupFrames = 10;

    /// <summary>Pixels every fighter must have flown from its start.</summary>
    private const double MinFlight = 100;

    /// <summary>Upper limit for the swarm to come in and fire: 10 s.</summary>
    private const int MaxApproachFrames = 600;

    /// <summary>Upper limit for breaking a fighter and seeing a swing-out: 15 s of fire.</summary>
    private const int MaxFireFrames = 900;

    /// <summary>Pixels per second of the first slot's rounds, the autocannon's in weapons.json, for leading the aim.</summary>
    private const double RoundSpeed = 1100;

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
        var fights = DataFiles.LoadFightList();
        if (arena is null || fight is null || !fights.IsSuccess)
        {
            GD.PushError($"{ArenaScenePath} did not load as an arena screen with a Fight node, or the fight data did not load: {fights.Error}");
            return false;
        }

        arena.Setup(null, SwarmFight);
        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var expected = fights.Value!.Find(SwarmFight).Enemies?.Sum(placement => placement.Count) ?? 0;
        var swarm = Fighters(fight);
        if (!CheckTools.Report(expected > 1 && swarm.Count == expected, $"The {SwarmFight} fight holds {swarm.Count} fighters; fights.json places {expected}."))
        {
            return false;
        }

        return await TheSwarmComesInAndFires(fight, swarm) && await RoundsBreakAFighterWhileTheSwarmSwingsOut(fight);
    }

    /// <summary>The indexes of the enemies among the fight's targets.</summary>
    private static List<int> Fighters(FightNode fight)
    {
        var targets = fight.State?.Targets ?? [];
        return [.. Enumerable.Range(0, targets.Count).Where(index => targets[index] is Enemy)];
    }

    private async Task<bool> TheSwarmComesInAndFires(FightNode fight, List<int> swarm)
    {
        var starts = swarm.Select(index => fight.State!.Targets[index].Position).ToList();
        var glowSeen = false;
        var roundSeen = false;
        var frames = 0;
        while (frames < MaxApproachFrames && !(glowSeen && roundSeen))
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            var state = fight.State!;
            glowSeen |= swarm.Any(index => state.Targets[index].WindUpFraction > 0);
            roundSeen |= state.HostileRounds.Count > 0;
            frames++;
        }

        var shortest = swarm.Select((index, order) => (fight.State!.Targets[index].Position - starts[order]).Length).Min();
        var passed = shortest >= MinFlight && glowSeen && roundSeen;
        return CheckTools.Report(passed, $"Every fighter flew at least {shortest:0} px in {frames} frames, nose glow {(glowSeen ? "seen" : "missing")}, their rounds {(roundSeen ? "seen" : "missing")}.");
    }

    private async Task<bool> RoundsBreakAFighterWhileTheSwarmSwingsOut(FightNode fight)
    {
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        var frames = 0;
        var roundSeen = false;
        var swungOut = false;
        while (frames < MaxFireFrames && !(Broken(fight) > 0 && swungOut) && fight.State!.Outcome is null)
        {
            await CheckTools.AimAt(this, _screen!, () => NearestFighter(fight), 1);
            var state = fight.State!;
            roundSeen |= state.Rounds.Count > 0;
            swungOut |= state.Targets.OfType<Enemy>().Any(enemy => !enemy.IsBroken && enemy.Pass.Phase == PassPhase.SwingOut);
            frames++;
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var passed = roundSeen && Broken(fight) > 0 && swungOut;
        return CheckTools.Report(passed, $"Left button held ahead of the nearest fighter for {frames} frames: rounds {(roundSeen ? "seen" : "missing")}, {Broken(fight)} broken, swing-out {(swungOut ? "seen" : "missing")}, hull {fight.Current.Hull:0} left.");
    }

    private static int Broken(FightNode fight)
    {
        return fight.State!.Targets.Count(target => target is Enemy && target.IsBroken);
    }

    /// <summary>Where a round fired now would meet the nearest fighter if it flew on as it does; the ship itself when none is left.</summary>
    private static Vec2 NearestFighter(FightNode fight)
    {
        var state = fight.State!;
        var ship = state.Ship.Motion;
        var nearest = state.Targets.Where(target => target is Enemy && !target.IsBroken).MinBy(target => (target.Position - ship.Position).Length);
        if (nearest is null)
        {
            return ship.Position;
        }

        var flightSeconds = (nearest.Position - ship.Position).Length / RoundSpeed;
        return nearest.Position + ((nearest.Velocity - ship.Velocity) * flightSeconds);
    }
}
