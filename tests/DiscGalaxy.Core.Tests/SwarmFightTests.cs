using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The fights of game/data/fights.json that hold a swarm (the pirates), flown for a minute at 60 steps a second with
/// the game's ship, arena and enemies, the ship's hull made too large to lose and its guns silent, so every enemy flies
/// the whole minute. Enemies fly through each other; swarm mates only slide aside from each other (decision 0025).
/// </summary>
public class SwarmFightTests
{
    private const double Step = 1.0 / 60;

    private const int Steps = 60 * 60;

    /// <summary>Two mates whose centers are nearer than this look like one sprite (the pirate is about 48 by 44 px).</summary>
    private const double Stacked = 10;

    /// <summary>Each fight with a swarm, against a ship that stays still.</summary>
    public static TheoryData<string> StillRuns()
    {
        return [.. SwarmFights()];
    }

    /// <summary>Each fight with a swarm, against a ship that stays still and one that circles at full thrust.</summary>
    public static TheoryData<string, double, double> Runs()
    {
        var data = new TheoryData<string, double, double>();
        foreach (var id in SwarmFights())
        {
            data.Add(id, 0, 0);
            data.Add(id, 1, 0.4);
        }

        return data;
    }

    /// <summary>
    /// Against a still ship every regroup ends with the whole swarm at the gathering point, so no pirate held up by a
    /// mate keeps the others waiting out the phase time. (Behind a circling ship the gathering point swings with its
    /// nose, and the swarm leaves on the phase time, as it did before decision 0025.) In the run that set this, none
    /// was waited out; with the old spacing push and bumps, one in the war party was.
    /// </summary>
    [Theory]
    [MemberData(nameof(StillRuns))]
    public void Mates_do_not_hold_each_other_up_at_the_gathering_point(string id)
    {
        var run = Fly(id, ShipInput.None);

        Assert.True(run.Regroups >= 3, $"{run.Regroups} regroups");
        Assert.True(run.WaitedOut == 0, $"{run.WaitedOut} of {run.Regroups} regroups waited out the phase time");
    }

    /// <summary>
    /// Two mates' centers come nearer than 10 px at the end of at most 1 in 100 steps: they slide aside from each
    /// other while they fly and strafe apart while they hold (in the run that set this, at most 12 of 3600 steps).
    /// </summary>
    [Theory]
    [MemberData(nameof(Runs))]
    public void A_swarm_never_stacks_into_one_sprite(string id, double thrust, double turn)
    {
        var run = Fly(id, ShipInput.None with { Thrust = thrust, Turn = turn });

        Assert.True(run.StackedSteps <= Steps / 100, $"{run.StackedSteps} of {Steps} steps with two mates stacked");
    }

    /// <summary>The fights that hold an enemy that flies in passes, the random fight left out.</summary>
    private static IEnumerable<string> SwarmFights()
    {
        var arena = GameDataFiles.Arena();
        var enemies = GameDataFiles.Enemies();
        return GameDataFiles.Fights().Fights
            .Where(fight => fight.Group != FightGroup.Random)
            .Where(fight => fight.Targets(arena, enemies).Value!.OfType<Enemy>().Any(enemy => enemy.Kind.Passes is not null))
            .Select(fight => fight.Id);
    }

    private static SwarmRun Fly(string id, ShipInput flight)
    {
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == id);
        var fight = Fight.Start(ship, [], plan.Targets(arena, GameDataFiles.Enemies()).Value!);
        var run = new SwarmRun(0, 0, 0);
        for (var step = 0; step < Steps; step++)
        {
            var before = Swarm(fight);
            fight = fight.Step(flight, WeaponInput.None, ship, arena, Step).Fight;
            run = run.After(before, Swarm(fight), Step);
        }

        return run;
    }

    /// <summary>The unbroken enemies that fly in passes; the game's fights have one swarm at most.</summary>
    private static List<Enemy> Swarm(Fight fight)
    {
        return [.. fight.Targets.OfType<Enemy>().Where(enemy => !enemy.IsBroken && enemy.Kind.Passes is not null)];
    }

    /// <summary>How many regroups ended, how many of them on the phase time, and how many steps ended with two mates stacked.</summary>
    private sealed record SwarmRun(int Regroups, int WaitedOut, int StackedSteps)
    {
        public SwarmRun After(IReadOnlyList<Enemy> before, IReadOnlyList<Enemy> after, double deltaSeconds)
        {
            var left = before.Count == after.Count
                && Enumerable.Range(0, after.Count).Any(index => before[index].Pass.Phase == PassPhase.Regroup && after[index].Pass.Phase == PassPhase.SwingOut);
            var waitedOut = left && before.Min(enemy => enemy.Pass.Seconds) + deltaSeconds >= before[0].Kind.Passes!.PhaseSeconds;
            return new SwarmRun(Regroups + (left ? 1 : 0), WaitedOut + (waitedOut ? 1 : 0), StackedSteps + (AnyStacked(after) ? 1 : 0));
        }

        private static bool AnyStacked(IReadOnlyList<Enemy> swarm)
        {
            for (var first = 0; first < swarm.Count; first++)
            {
                for (var second = first + 1; second < swarm.Count; second++)
                {
                    if ((swarm[first].Position - swarm[second].Position).Length < Stacked)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
