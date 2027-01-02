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

    /// <summary>Each fight with a swarm at every level, against a ship that stays still and one that circles at full thrust.</summary>
    public static TheoryData<string, Difficulty, double, double> Runs()
    {
        var data = new TheoryData<string, Difficulty, double, double>();
        foreach (var id in SwarmFights())
        {
            foreach (var difficulty in Enum.GetValues<Difficulty>())
            {
                data.Add(id, difficulty, 0, 0);
                data.Add(id, difficulty, 1, 0.4);
            }
        }

        return data;
    }

    /// <summary>
    /// Against a still ship no regroup waits out the phase time because a pirate short of the gathering point has a
    /// mate nearer than the spacing in its way. (Behind a circling ship the gathering point swings with its nose, and the
    /// swarm leaves on the phase time, as it did before decision 0025.) A regroup may still wait out the phase time for
    /// a pirate that flies round an asteroid: the raider's strikes push the still ship about, and in the war party after
    /// M7 task 8b they push it beside the asteroid at (1300, 300), between it and the gathering point. With the old
    /// spacing push and bumps, one regroup in the war party was held up by mates.
    /// </summary>
    [Theory]
    [MemberData(nameof(StillRuns))]
    public void Mates_do_not_hold_each_other_up_at_the_gathering_point(string id)
    {
        var run = Fly(id, Difficulty.Easy, ShipInput.None);

        Assert.True(run.Regroups >= 3, $"{run.Regroups} regroups");
        Assert.True(run.HeldUp == 0, $"{run.HeldUp} of {run.Regroups} regroups waited out the phase time for a pirate held up by a mate ({run.WaitedOut} waited out in all)");
    }

    /// <summary>
    /// Two mates' centers come nearer than 10 px at the end of at most 1 in 100 steps: they slide aside from each
    /// other while they fly and strafe apart while they hold (in the run that set this, at most 12 of 3600 steps).
    /// </summary>
    [Theory]
    [MemberData(nameof(Runs))]
    public void A_swarm_never_stacks_into_one_sprite(string id, Difficulty difficulty, double thrust, double turn)
    {
        var run = Fly(id, difficulty, ShipInput.None with { Thrust = thrust, Turn = turn });

        Assert.True(run.StackedSteps <= Steps / 100, $"{run.StackedSteps} of {Steps} steps with two mates stacked");
    }

    /// <summary>The fights that hold an enemy that flies in a swarm, the random fight left out.</summary>
    private static IEnumerable<string> SwarmFights()
    {
        var arena = GameDataFiles.Arena();
        var enemies = GameDataFiles.Enemies();
        return GameDataFiles.Fights().Fights
            .Where(fight => fight.Group != FightGroup.Random)
            .Where(fight => fight.Targets(arena, enemies).Value!.OfType<Enemy>().Any(enemy => enemy.Kind.FliesInSwarm))
            .Select(fight => fight.Id);
    }

    private static SwarmRun Fly(string id, Difficulty difficulty, ShipInput flight)
    {
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == id);
        var fight = Fight.Start(ship, [], plan.Targets(arena, GameDataFiles.Enemies().At(difficulty).Value!).Value!);
        var run = new SwarmRun(0, 0, 0, 0);
        for (var step = 0; step < Steps; step++)
        {
            var next = fight.Step(flight, WeaponInput.None, ship, arena, Step).Fight;
            run = run.After(fight, next, arena, Step);
            fight = next;
        }

        return run;
    }

    /// <summary>The unbroken enemies that fly in a swarm; the game's fights have one swarm at most.</summary>
    private static List<Enemy> Swarm(Fight fight)
    {
        return [.. fight.Targets.OfType<Enemy>().Where(enemy => !enemy.IsBroken && enemy.Kind.FliesInSwarm)];
    }

    /// <summary>
    /// How many regroups ended, how many of them on the phase time, how many of those with a pirate held up by a mate,
    /// and how many steps ended with two mates stacked.
    /// </summary>
    private sealed record SwarmRun(int Regroups, int WaitedOut, int HeldUp, int StackedSteps)
    {
        public SwarmRun After(Fight beforeStep, Fight afterStep, ArenaLayout arena, double deltaSeconds)
        {
            var before = Swarm(beforeStep);
            var after = Swarm(afterStep);
            var left = before.Count == after.Count
                && Enumerable.Range(0, after.Count).Any(index => before[index].CurrentPhase.Regroup is not null && after[index].CurrentPhase.Flank is not null);
            var waitedOut = left && before.Min(enemy => enemy.Phase.Seconds) + deltaSeconds >= before[0].CurrentPhase.Regroup!.WaitSeconds;
            var heldUp = waitedOut && HeldUpByMate(beforeStep, before, arena);
            return new SwarmRun(Regroups + (left ? 1 : 0), WaitedOut + (waitedOut ? 1 : 0), HeldUp + (heldUp ? 1 : 0), StackedSteps + (AnyStacked(after) ? 1 : 0));
        }

        /// <summary>A pirate short of the gathering point (beyond the arrive radius) has a mate nearer than the spacing.</summary>
        private static bool HeldUpByMate(Fight fight, IReadOnlyList<Enemy> swarm, ArenaLayout arena)
        {
            var regroup = swarm[0].CurrentPhase.Regroup!;
            var self = fight.Targets.ToList().FindIndex(target => target is Enemy { IsBroken: false, Kind.FliesInSwarm: true });
            var point = regroup.GatheringPoint(swarm[0], new Surroundings(fight.Ship.Motion, fight.Targets, self, arena, fight.Seconds));
            return Enumerable.Range(0, swarm.Count).Any(pirate => (swarm[pirate].Position - point).Length > regroup.ArriveRadius
                && Enumerable.Range(0, swarm.Count).Any(mate => mate != pirate && (swarm[mate].Position - swarm[pirate].Position).Length < regroup.Spacing));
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
