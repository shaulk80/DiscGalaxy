using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the largest mixed fight, run headless by scripts/build.ps1: the arena is set up with the war party of
/// fights.json (a gunship, a raider and pirates), as the loadout screen's fight list does, and the ship waits at its
/// start. The fight must hold enemies of three kinds; within 20 s, or until the ship is lost, every enemy must have
/// flown off its start, at least two kinds must have hurt the ship, and hulls of two kinds of enemy may overlap in at
/// most 1 of 100 frames (they steer around and bump off each other, decision 0023). Run in a window with
/// "-- --shots=&lt;folder&gt;", it saves the screen 4 s and 8 s in as mixed-4s.png and mixed-8s.png. Exit code 0 on
/// success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class MixedFightCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string MixedFight = "war-party";

    private const int WarmupFrames = 10;

    /// <summary>The longest the check watches the fight: 20 s.</summary>
    private const int MaxFrames = 1200;

    /// <summary>Pixels each enemy must have flown from its start.</summary>
    private const double MinFlown = 200;

    private static readonly Dictionary<int, string> Shots = new() { [240] = "mixed-4s", [480] = "mixed-8s" };

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Mixed fight check passed." : "Mixed fight check FAILED.");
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

        arena.Setup(null, MixedFight);
        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var starts = Enemies(fight).Select(enemy => enemy.Position).ToList();
        var kinds = Enemies(fight).Select(enemy => enemy.Kind.Id).Distinct().Count();
        if (!CheckTools.Report(kinds == 3, $"The {MixedFight} fight holds {starts.Count} enemies of {kinds} kind(s); it must hold three kinds."))
        {
            return false;
        }

        var watch = await Watch(fight);
        return EveryEnemyFlew(fight, starts) && SeveralKindsHurtTheShip(fight) && FewOverlaps(watch);
    }

    private static List<Enemy> Enemies(FightNode fight)
    {
        return [.. fight.State!.Targets.OfType<Enemy>()];
    }

    private async Task<Watched> Watch(FightNode fight)
    {
        var frames = 0;
        var overlaps = 0;
        while (frames < MaxFrames && fight.State?.Outcome is null)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            frames++;
            overlaps += AnyOverlap(Enemies(fight).Where(enemy => !enemy.IsBroken).ToList()) ? 1 : 0;
            if (Shots.TryGetValue(frames, out var name))
            {
                CheckTools.SaveShot(_screen!, name);
            }
        }

        return new Watched(frames, overlaps);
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

    private static bool FewOverlaps(Watched watch)
    {
        return CheckTools.Report(watch.Overlaps * 100 <= watch.Frames, $"Hulls of two kinds of enemy overlapped in {watch.Overlaps} of {watch.Frames} frames; at most 1 in 100 may.");
    }

    /// <summary>True when the hulls of two enemies of different kinds overlap.</summary>
    private static bool AnyOverlap(IReadOnlyList<Enemy> enemies)
    {
        return enemies.Where((enemy, index) => enemies.Skip(index + 1)
            .Any(other => other.Kind.Id != enemy.Kind.Id && HullOverlap.Between(enemy.Outline, other.Outline) is not null)).Any();
    }

    /// <summary>How many frames the check watched, and in how many two kinds of enemy overlapped.</summary>
    private readonly record struct Watched(int Frames, int Overlaps);
}
