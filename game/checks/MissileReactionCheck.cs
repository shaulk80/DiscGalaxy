using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the enemies' reaction to a missile (decision 0043), run headless by scripts/build.ps1: the balanced hull
/// with the blast missile in slot 2 stays still in two fights at Hard. In the pirate swarm it launches at the swarm
/// once all gather: every fighter must dash at the scatter speed of the data, two of them at least a right angle
/// apart, and none before its reaction time. In the gunship fight it launches from afar: the gunship must turn its nose to the missile,
/// start no wind-up meanwhile and lose no hull point. Exit code 0 on success. Not exported (export_presets.cfg
/// excludes checks/).
/// </summary>
public partial class MissileReactionCheck : Node
{
    private const string SwarmFight = "pirate-swarm";

    private const string GunshipFight = "brakk-gunship";

    /// <summary>Upper limit for the enemies to come where the missile is launched at them: 20 s.</summary>
    private const int MaxApproachFrames = 1200;

    /// <summary>Upper limit for a missile to leave and burst: 3 s.</summary>
    private const int MaxFlightFrames = 180;

    /// <summary>The missile is launched at the gunship from this near: far enough for a long flight, within the missile's range.</summary>
    private const double GunshipLaunchDistance = 1100;

    /// <summary>The share of the scatter speed a fighter must move at to count as dashing.</summary>
    private const double DashShare = 0.9;

    /// <summary>Radians the gunship's nose may be off the missile at its burst.</summary>
    private const double NoseTolerance = 0.1;

    public override async void _Ready()
    {
        var passed = await TheSwarmScatters() & await TheGunshipGuards();
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Missile reaction check passed." : "Missile reaction check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> TheSwarmScatters()
    {
        var screen = CheckTools.AddGameViewport(this);
        var check = await StartFight(screen, SwarmFight);
        if (check is null || !await Until(check.Fight, () => Enemies(check.Fight).All(enemy => enemy.CurrentPhase.Regroup is not null)))
        {
            return CheckTools.Report(false, $"The fighters of {SwarmFight} did not all gather.");
        }

        var scatter = Enemies(check.Fight)[0].CurrentPhase.Regroup!.Scatter;
        if (scatter is null)
        {
            return CheckTools.Report(false, $"The fighters of {SwarmFight} have no scatter at {Difficulty.Hard}.");
        }

        var bearings = new Dictionary<int, double>();
        var early = false;
        await Launch(screen, check.Fight, missile =>
        {
            foreach (var dash in Dashes(check.Fight, scatter.Speed * DashShare))
            {
                early |= missile.SecondsFlown < scatter.MissileReaction;
                bearings[dash.Key] = dash.Value;
            }
        });
        var fighters = check.Fight.State!.Targets.Count;
        var widest = bearings.Values.SelectMany(one => bearings.Values.Select(other => Apart(one, other))).DefaultIfEmpty(0).Max();
        var passed = bearings.Count == fighters && widest >= Math.PI / 2 && !early;
        Close(screen);
        return CheckTools.Report(passed, $"A missile at the gathering swarm: {bearings.Count} of {fighters} fighters dashed, up to {widest:0.0} rad apart, {(early ? "before" : "not before")} {scatter.MissileReaction} s.");
    }

    private async Task<bool> TheGunshipGuards()
    {
        var screen = CheckTools.AddGameViewport(this);
        var check = await StartFight(screen, GunshipFight);
        if (check is null || !await Until(check.Fight, () => Distance(check.Fight) < GunshipLaunchDistance))
        {
            return CheckTools.Report(false, $"The gunship of {GunshipFight} did not come within {GunshipLaunchDistance} px.");
        }

        var guarded = 0;
        var signaled = false;
        var gap = Math.PI;
        await Launch(screen, check.Fight, missile =>
        {
            var gunship = Enemies(check.Fight)[0];
            if (!gunship.Phase.Guarding)
            {
                return;
            }

            guarded++;
            signaled |= gunship.Gun.Signaling;
            gap = Math.Abs(Math.IEEERemainder((missile.Position - gunship.Position).Angle - gunship.Motion.Heading, Math.Tau));
        });
        var hull = Enemies(check.Fight)[0].Hull;
        var passed = guarded > 0 && !signaled && gap <= NoseTolerance && hull == Enemies(check.Fight)[0].FullHull;
        Close(screen);
        return CheckTools.Report(passed, $"A missile at the gunship: it guarded for {guarded} frames, its nose {gap:0.00} rad off the missile at the end, {(signaled ? "a" : "no")} wind-up meanwhile, hull {hull:0} left.");
    }

    private async Task<HullCheckFight?> StartFight(SubViewport screen, string fightId)
    {
        var check = await HullCheckFight.Start(this, screen, CheckTools.BalancedHull, ["autocannon", "missile"], fightId, Difficulty.Hard);
        CheckTools.PressAndRelease(screen, Key.Key2);
        return check;
    }

    /// <summary>Launches one missile at the enemy in the middle and calls back after every frame of its flight.</summary>
    private async Task Launch(SubViewport screen, FightNode fight, Action<Missile> inFlight)
    {
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        for (var frame = 0; frame < MaxFlightFrames; frame++)
        {
            await CheckTools.AimAt(this, screen, () => Middle(fight), 1);
            var missiles = fight.State!.Missiles;
            if (missiles.Count > 0)
            {
                CheckTools.SetMouseHeld(MouseButton.Left, false);
                inFlight(missiles[0]);
            }
            else if (!Input.IsMouseButtonPressed(MouseButton.Left))
            {
                return;
            }
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
    }

    private async Task<bool> Until(FightNode fight, Func<bool> reached)
    {
        for (var frame = 0; frame < MaxApproachFrames && fight.State?.Outcome is null; frame++)
        {
            if (reached())
            {
                return true;
            }

            await CheckTools.WaitPhysicsFrames(this, 1);
        }

        return false;
    }

    private static List<Enemy> Enemies(FightNode fight)
    {
        return [.. fight.State!.Targets.OfType<Enemy>().Where(enemy => !enemy.IsBroken)];
    }

    private static double Distance(FightNode fight)
    {
        return (Enemies(fight)[0].Position - fight.Current.Motion.Position).Length;
    }

    /// <summary>The position of the enemy nearest to the center of all of them.</summary>
    private static Vec2 Middle(FightNode fight)
    {
        var positions = Enemies(fight).Select(enemy => enemy.Position).ToList();
        if (positions.Count == 0)
        {
            return Vec2.Zero;
        }

        var center = positions.Aggregate(Vec2.Zero, (sum, position) => sum + position) * (1.0 / positions.Count);
        return positions.MinBy(position => (position - center).Length);
    }

    /// <summary>The bearing each scattering fighter dashes in, by its place among the targets, for those that move that way at the speed.</summary>
    private static Dictionary<int, double> Dashes(FightNode fight, double speed)
    {
        var dashes = new Dictionary<int, double>();
        for (var index = 0; index < fight.State!.Targets.Count; index++)
        {
            if (fight.State.Targets[index] is Enemy { Phase.Scatter: { } bearing } enemy && enemy.Velocity.Dot(Vec2.FromAngle(bearing)) >= speed)
            {
                dashes[index] = bearing;
            }
        }

        return dashes;
    }

    /// <summary>Radians between two bearings, 0 to pi.</summary>
    private static double Apart(double one, double other)
    {
        return Math.Abs(Math.IEEERemainder(one - other, Math.Tau));
    }

    /// <summary>Takes the fight off the screen, so it does not run on beside the next one.</summary>
    private static void Close(SubViewport screen)
    {
        screen.GetParent().QueueFree();
    }
}
