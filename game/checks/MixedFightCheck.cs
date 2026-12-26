using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the largest mixed fights, run headless by scripts/build.ps1: the arena is set up with the war party of
/// fights.json (a gunship, a raider and pirates), then with the siege party (a mortar, a rocket boat and menders) and the ambush party (a raider, a minelayer and a stalker), as the
/// loadout screen's fight list does, and the ship waits at its start. Each fight must hold enemies of three kinds; within 20 s, or until the ship is lost, every enemy must have
/// flown off its start, at least two kinds must have hurt the ship, no regroup of the pirates may have waited out its
/// phase time for a mate held up, and two pirates' centers may come nearer than 10 px in at most 1 of 100 frames
/// (enemies fly through each other, mates slide aside, decision 0025). Run in a window with
/// "-- --shots=&lt;folder&gt;", it saves the screen 4 s and 8 s into each, such as war-party-4s.png. Exit code 0 on
/// success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class MixedFightCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private static readonly string[] MixedFights = ["war-party", "siege-party", "ambush-party"];

    private const int WarmupFrames = 10;

    /// <summary>The longest the check watches the fight: 20 s.</summary>
    private const int MaxFrames = 1200;

    /// <summary>Pixels each enemy must have flown from its start.</summary>
    private const double MinFlown = 200;

    /// <summary>Two pirates whose centers are nearer than this look like one sprite.</summary>
    private const double StackDistance = 10;

    /// <summary>A regroup that ends this near its phase time, in seconds (a few frames), counts as waited out.</summary>
    private const double WaitMargin = 0.1;

    private static readonly Dictionary<int, string> Shots = new() { [240] = "4s", [480] = "8s" };

    private SubViewport? _screen;

    public override async void _Ready()
    {
        var passed = true;
        for (var index = 0; passed && index < MixedFights.Length; index++)
        {
            _screen = CheckTools.AddGameViewport(this);
            passed = await RunSteps(MixedFights[index]);
            CheckTools.CloseViewport(_screen);
        }

        GD.Print(passed ? "Mixed fight check passed." : "Mixed fight check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(string fightId)
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || fight is null)
        {
            GD.PushError($"{ArenaScenePath} did not load as an arena screen with a Fight node.");
            return false;
        }

        arena.Setup(null, fightId);
        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var starts = Enemies(fight).Select(enemy => enemy.Position).ToList();
        var kinds = Enemies(fight).Select(enemy => enemy.Kind.Id).Distinct().Count();
        if (!CheckTools.Report(kinds == 3, $"The {fightId} fight holds {starts.Count} enemies of {kinds} kind(s); it must hold three kinds."))
        {
            return false;
        }

        var watch = await Watch(fight, fightId);
        return EveryEnemyFlew(fight, starts) && SeveralKindsHurtTheShip(fight) && MatesFlewFree(watch);
    }

    private static List<Enemy> Enemies(FightNode fight)
    {
        return [.. fight.State!.Targets.OfType<Enemy>()];
    }

    /// <summary>The unbroken enemies that fly in a swarm: the pirates.</summary>
    private static List<Enemy> Swarm(FightNode fight)
    {
        return [.. Enemies(fight).Where(enemy => !enemy.IsBroken && enemy.Kind.FliesInSwarm)];
    }

    private async Task<Watched> Watch(FightNode fight, string fightId)
    {
        var watch = new Watched(0, 0, 0, 0);
        while (watch.Frames < MaxFrames && fight.State?.Outcome is null)
        {
            var before = Swarm(fight);
            await CheckTools.WaitPhysicsFrames(this, 1);
            watch = watch.After(before, Swarm(fight));
            if (Shots.TryGetValue(watch.Frames, out var name))
            {
                CheckTools.SaveShot(_screen!, $"{fightId}-{name}");
            }
        }

        return watch;
    }

    private static bool EveryEnemyFlew(FightNode fight, IReadOnlyList<Vec2> starts)
    {
        var flown = Enemies(fight).Select((enemy, index) => (enemy.Position - starts[index]).Length).ToList();
        return CheckTools.Report(flown.All(distance => distance >= MinFlown), $"The enemies flew {string.Join(", ", flown.Select(distance => $"{distance:0}"))} px from their starts; each must fly {MinFlown:0}.");
    }

    private static bool SeveralKindsHurtTheShip(FightNode fight)
    {
        var sources = fight.State!.Damage.Entries.Select(entry => entry.Source.Kind?.Name).Distinct().ToList();
        return CheckTools.Report(sources.Count >= 2, $"The ship was hurt by: {string.Join(", ", sources)}; at least two kinds must hurt it.");
    }

    private static bool MatesFlewFree(Watched watch)
    {
        var free = CheckTools.Report(watch.WaitedOut == 0, $"{watch.WaitedOut} of {watch.Regroups} regroups of the pirates waited out their phase time; none may.");
        var apart = CheckTools.Report(watch.Stacked * 100 <= watch.Frames, $"Two pirates were stacked in {watch.Stacked} of {watch.Frames} frames; at most 1 in 100 may.");
        return free && apart;
    }

    /// <summary>True when two pirates' centers are nearer than <see cref="StackDistance"/>.</summary>
    private static bool AnyStacked(IReadOnlyList<Enemy> swarm)
    {
        return swarm.Where((enemy, index) => swarm.Skip(index + 1)
            .Any(other => (enemy.Position - other.Position).Length < StackDistance)).Any();
    }

    /// <summary>
    /// How many frames the check watched, how many regroups of the pirates ended and how many of them on the phase
    /// time (the last one to arrive had waited it out), and in how many frames two pirates were stacked.
    /// </summary>
    private readonly record struct Watched(int Frames, int Regroups, int WaitedOut, int Stacked)
    {
        public Watched After(IReadOnlyList<Enemy> before, IReadOnlyList<Enemy> after)
        {
            var left = before.Count == after.Count
                && Enumerable.Range(0, after.Count).Any(index => before[index].CurrentPhase.Regroup is not null && after[index].CurrentPhase.Flank is not null);
            var waitedOut = left && before.Min(enemy => enemy.Phase.Seconds) >= before[0].CurrentPhase.Regroup!.WaitSeconds - WaitMargin;
            return new Watched(Frames + 1, Regroups + (left ? 1 : 0), WaitedOut + (waitedOut ? 1 : 0), Stacked + (AnyStacked(after) ? 1 : 0));
        }
    }
}
