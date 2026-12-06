using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the hull and the shield, run headless by scripts/build.ps1: in a fresh arena the ship is put halfway
/// between the first turret (a drone with a gun in arena.json) and the arena center, at rest. Without the shield
/// the turret winds up, fires, and its round takes hull points, as the HUD's hull bar shows. Then, with the right
/// button held, the shield goes up and the next round takes energy instead of hull. Exit code 0 on success. Not
/// exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class ShieldCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const int WarmupFrames = 10;

    /// <summary>Upper limit for one turret cycle to land a round: 8 s.</summary>
    private const int MaxCycleFrames = 480;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        CheckTools.SetMouseHeld(MouseButton.Right, false);
        GD.Print(passed ? "Shield check passed." : "Shield check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        var hullBar = arena?.GetNodeOrNull<HudBarView>("Hud/Hull");
        if (arena is null || fight is null || hullBar is null)
        {
            GD.PushError($"{ArenaScenePath} did not load with a Fight node and a hull bar.");
            return false;
        }

        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        if (!PlaceInTurretRange(fight))
        {
            return false;
        }

        return await UnshieldedHitTakesHull(fight, hullBar) && await ShieldTakesTheNextHit(fight);
    }

    /// <summary>Puts the ship at rest halfway from the first turret toward the arena center.</summary>
    private static bool PlaceInTurretRange(FightNode fight)
    {
        var state = fight.State!;
        var turret = state.Targets.OfType<Drone>().FirstOrDefault(drone => drone.Placement.Gun is not null);
        var arena = DataFiles.LoadArena().Value;
        var ship = DataFiles.LoadShip().Value;
        if (turret.Placement?.Gun is not { } gun || arena is null || ship is null)
        {
            Report(false, "The arena has a turret (a drone with a 'gun' in arena.json).");
            return false;
        }

        var toCenter = turret.Position * (-1 / turret.Position.Length);
        var spot = new ShipState(turret.Position + (toCenter * (gun.Range / 2)), Vec2.Zero, 0);
        if (!ArenaCollisions.IsClear(spot, ship.HullShape, arena))
        {
            Report(false, $"The spot halfway from the turret to the center, {spot.Position}, is clear of asteroids and the wall.");
            return false;
        }

        fight.Place(spot);
        Report(true, $"Ship placed at ({spot.Position.X:0}, {spot.Position.Y:0}), {gun.Range / 2:0} px from the turret at ({turret.Position.X:0}, {turret.Position.Y:0}).");
        return true;
    }

    private async Task<bool> UnshieldedHitTakesHull(FightNode fight, HudBarView hullBar)
    {
        var start = fight.Current.Hull;
        var windUpSeen = false;
        var frames = await WaitUntil(fight, () =>
        {
            windUpSeen |= fight.State!.Targets.Any(target => target.WindUpFraction > 0);
            return fight.Current.Hull < start;
        });

        await CheckTools.WaitFrames(this, 2);
        var hull = fight.Current.Hull;
        var shown = hullBar.Fraction;
        var expected = hull / (fight.HullPoints ?? 1);
        var passed = windUpSeen && hull < start && System.Math.Abs(shown - expected) < 1e-6;
        Report(passed, $"Shield down: wind-up {(windUpSeen ? "seen" : "missing")}, hull {start:0} to {hull:0} after {frames} frames, hull bar at {shown:0.00} (expected {expected:0.00}).");
        return passed;
    }

    private async Task<bool> ShieldTakesTheNextHit(FightNode fight)
    {
        CheckTools.SetMouseHeld(MouseButton.Right, true);
        await CheckTools.WaitPhysicsFrames(this, 2);
        var hull = fight.Current.Hull;
        var raised = fight.Current.Shield.On;

        // A round fired with the shield up has landed once the turret cooled down and no round is in flight.
        var fired = false;
        var frames = await WaitUntil(fight, () =>
        {
            var state = fight.State!;
            fired |= state.HostileRounds.Count > 0;
            return fired && state.HostileRounds.Count == 0;
        });

        CheckTools.SetMouseHeld(MouseButton.Right, false);
        var ship = fight.Current;
        var passed = raised && fired && ship.Shield.On && ship.Hull == hull;
        Report(passed, $"Right button held: shield {(raised ? "raised" : "down")}, a round {(fired ? "landed" : "never came")} after {frames} frames, hull {hull:0} to {ship.Hull:0}, energy {ship.Energy.Amount:0}.");
        return passed;
    }

    /// <summary>Waits physics frames until the condition holds or the limit is up; tells how many it waited.</summary>
    private async Task<int> WaitUntil(FightNode fight, System.Func<bool> condition)
    {
        var frames = 0;
        while (frames < MaxCycleFrames && fight.State is not null && !condition())
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            frames++;
        }

        return frames;
    }

    private static void Report(bool passed, string text)
    {
        if (passed)
        {
            GD.Print($"Pass. {text}");
        }
        else
        {
            GD.PushError($"FAIL. {text}");
        }
    }
}
