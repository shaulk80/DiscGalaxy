using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the swarm missile (decision 0036), run headless by scripts/build.ps1: the balanced hull with the swarm
/// missile in slot 2 starts the training fight; with slot 2 active and the mouse held on the group of three practice
/// drones, each launch leaves the slot's pod as its count of missiles in a fan as wide as its spread, the missiles lock
/// as many different drones as there are near the mouse, and each launch asks for the swarm missile's sound.
/// Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class SwarmMissileCheck : Node
{
    /// <summary>The id of the swarm missile in game/data/weapons.json.</summary>
    private const string SwarmMissile = "swarm-missile";

    /// <summary>The id in game/data/sounds.json the swarm missile names.</summary>
    private const string SwarmSound = "swarm-missile";

    /// <summary>The slot the swarm missile goes in, from 0.</summary>
    private const int Slot = 1;

    /// <summary>Frames of fire, 3 s: long enough for the launcher to fire at least twice.</summary>
    private const int FireFrames = 180;

    /// <summary>Pixels a missile may lie from its pod after its first step, beyond the move of that step.</summary>
    private const double PodTolerance = 2;

    /// <summary>Radians the fan's width may differ from the spread in the data.</summary>
    private const double WidthTolerance = 0.01;

    /// <summary>The middle of the group of three practice drones in game/data/arenas/asteroid-field.json.</summary>
    private static readonly Vec2 DroneGroup = new(245, 420);

    public override async void _Ready()
    {
        var passed = await RunSteps(CheckTools.AddGameViewport(this));
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Swarm missile check passed." : "Swarm missile check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var check = await HullCheckFight.Start(this, screen, CheckTools.BalancedHull, ["autocannon", SwarmMissile]);
        var launcher = check?.Fight.State?.Armament.Slots[Slot].Weapon;
        if (check is null || launcher?.Id != SwarmMissile || launcher.Missile is not { Count: > 1 } swarm)
        {
            return CheckTools.Report(false, $"Slot {Slot + 1} of the balanced hull does not hold the swarm missile with several missiles a launch.");
        }

        CheckTools.PressAndRelease(screen, Key.Key2);
        await CheckTools.WaitPhysicsFrames(this, 1);
        var passed = await LaunchesSpreadTheirLocks(screen, check.Fight, swarm);
        return passed & check.Sounds.Report("the swarm missile", SwarmSound);
    }

    private async Task<bool> LaunchesSpreadTheirLocks(SubViewport screen, FightNode fight, MissileParameters swarm)
    {
        var launches = 0;
        var bad = new List<string>();
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        for (var frame = 0; frame < FireFrames; frame++)
        {
            await CheckTools.AimAt(this, screen, () => DroneGroup, 1);
            var state = fight.State!;
            var launched = state.Missiles.Where(missile => IsNew(missile, swarm)).ToList();
            if (launched.Count == 0)
            {
                continue;
            }

            launches++;
            if (LaunchProblem(state, launched, swarm) is { } problem)
            {
                bad.Add(problem);
            }
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var detail = bad.Count == 0 ? $"each {swarm.Count} missiles in a fan from the pod, locking every drone near the mouse" : string.Join("; ", bad);
        return CheckTools.Report(launches >= 2 && bad.Count == 0, $"Mouse on the drone group, slot 2 held: {launches} launches, {detail}.");
    }

    /// <summary>What is wrong with one launch, or null: its count, where it left, the fan's width, and its locks.</summary>
    private static string? LaunchProblem(Fight state, IReadOnlyList<Missile> launched, MissileParameters swarm)
    {
        if (launched.Count != swarm.Count)
        {
            return $"{launched.Count} missiles in one step";
        }

        var pod = HullCheckFight.Pod(state, Slot);
        var step = swarm.Speed / Engine.PhysicsTicksPerSecond;
        if (!launched.All(missile => (missile.Position - pod).Length < step + PodTolerance))
        {
            return "a missile not from the pod";
        }

        var headings = launched.Select(missile => missile.Heading).ToList();
        var width = System.Math.IEEERemainder(headings.Max() - headings.Min(), 2 * System.Math.PI);
        var near = MissileLock.Targets(state.Targets, DroneGroup, swarm.LockRadius, swarm.Count).Count;
        var locked = launched.Select(missile => missile.Target).OfType<int>().Distinct().Count();
        if (System.Math.Abs(width - swarm.Spread) > WidthTolerance + (swarm.TurnRate / Engine.PhysicsTicksPerSecond * 2) || near < 2 || locked != near)
        {
            return $"a fan {width:0.000} rad wide (spread {swarm.Spread}), {locked} drones locked of {near} near the mouse";
        }

        return null;
    }

    /// <summary>The missile was launched in the last step: one step less than its whole flight is left.</summary>
    private static bool IsNew(Missile missile, MissileParameters swarm)
    {
        return missile.SecondsLeft >= swarm.FlightSeconds - (1.5 / Engine.PhysicsTicksPerSecond);
    }
}
