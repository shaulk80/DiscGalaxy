using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the Choir verger's fight (decision 0058), run headless by scripts/build.ps1: the arena is set up with that
/// fight of fights.json, as the loadout screen's fight list does, and the ship waits at its start. The verger must come in,
/// wind up, throw its branch, hit the still ship and have the branch back; its wind-up, the throw and the hit must ask for
/// their sounds. Then it stands at a set place and throws again: the raised shield must take the hit without harm to the
/// hull, and an asteroid put in the way must send the branch home before it reaches the ship. Exit code 0 on success. Not
/// exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class VergerCheck : Node
{
    private const string VergerFight = "choir-verger";

    /// <summary>Upper limit for the verger to come in, throw, and have its branch back: 15 s.</summary>
    private const int MaxFrames = 900;

    /// <summary>A throw from a set place and its way back: 3 s, less than the verger's shortest time to the next hit.</summary>
    private const int ThrowFrames = 180;

    /// <summary>Pixels from the ship to the verger put in its place.</summary>
    private const double Gap = 450;

    /// <summary>Frames between two screenshots, taken only when a folder for them is given.</summary>
    private const int ShotEvery = 12;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        CheckTools.SetMouseHeld(MouseButton.Right, false);
        GD.Print(passed ? "Verger check passed." : "Verger check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var check = await HullCheckFight.Start(this, _screen!, CheckTools.BalancedHull, fightId: VergerFight);
        if (check?.Fight.State?.Targets is not [Enemy { Kind.Thrower: { WindUpSound: { } windUp, Sound: { } sound } thrower }])
        {
            return CheckTools.Report(false, $"The {VergerFight} fight must hold one enemy with a thrower that names its sounds.");
        }

        return await ItThrowsAtTheStillShip(check.Fight, thrower)
            && check.Sounds.Report("its wind-up, throw and hit", windUp, sound, FightSounds.ShipHullHit)
            && await TheRaisedShieldTakesTheHit(check.Fight)
            && await AnAsteroidSendsTheBranchHome(check.Fight);
    }

    private async Task<bool> ItThrowsAtTheStillShip(FightNode fight, ThrowerParameters thrower)
    {
        var full = fight.Current.Hull;
        var windUpSeen = false;
        var thrown = false;
        var frames = 0;
        while (frames < MaxFrames && !(thrown && fight.State!.HostileBranches.Count == 0))
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            windUpSeen |= fight.State!.Targets[0].WindUpFraction > 0;
            thrown |= fight.State.HostileBranches.Count > 0;
            frames++;
            if (windUpSeen && frames % ShotEvery == 0)
            {
                CheckTools.SaveShot(_screen!, $"verger-{frames}");
            }
        }

        var lost = full - fight.Current.Hull;
        var passed = windUpSeen && thrown && frames < MaxFrames && (lost == thrower.Damage || lost == 2 * thrower.Damage);
        return CheckTools.Report(passed, $"In {frames} frames: wind-up {(windUpSeen ? "seen" : "missing")}, branch {(thrown ? "thrown and back" : "not thrown")}, {lost} hull lost (expected {thrower.Damage} for each way that hits).");
    }

    private async Task<bool> TheRaisedShieldTakesTheHit(FightNode fight)
    {
        Throws(fight, new Vec2(0, 0));
        CheckTools.SetMouseHeld(MouseButton.Right, true);
        var before = fight.Current;
        await CheckTools.WaitPhysicsFrames(this, ThrowFrames / 4);
        CheckTools.SaveShot(_screen!, "verger-shield");
        var after = fight.Current;
        CheckTools.SetMouseHeld(MouseButton.Right, false);
        await CheckTools.WaitPhysicsFrames(this, ThrowFrames);
        var taken = fight.State!.Damage.Entries;
        var shielded = taken.Count > 0 && taken[0].Shield > 0;
        return CheckTools.Report(shielded && after.Hull == before.Hull, $"The branch met the raised shield: the shield took {(shielded ? taken[0].Shield : 0):0}, ship hull {before.Hull:0} -> {after.Hull:0}.");
    }

    /// <summary>The ship and the verger to both sides of the arena's first asteroid, with the branch about to leave toward the ship.</summary>
    private async Task<bool> AnAsteroidSendsTheBranchHome(FightNode fight)
    {
        var rock = DataFiles.LoadArena().Value!.Asteroids[0];
        Throws(fight, rock.Shape.Center - new Vec2(rock.Radius + 100, 0));
        var before = fight.Current.Hull;
        var bounced = 0;
        void Count(FightStep step) => bounced += step.Hits.Count(hit => hit.Target == HitTarget.Asteroid);
        fight.Stepped += Count;
        await CheckTools.WaitPhysicsFrames(this, ThrowFrames / 6);
        CheckTools.SaveShot(_screen!, "verger-rock");
        await CheckTools.WaitPhysicsFrames(this, ThrowFrames / 2);
        fight.Stepped -= Count;
        var gone = fight.State!.HostileBranches.Count == 0;
        var passed = bounced == 1 && gone && fight.Current.Hull == before;
        return CheckTools.Report(passed, $"A branch thrown at an asteroid: {bounced} bounce, {(gone ? "back" : "still out")}, ship hull {before:0} -> {fight.Current.Hull:0}.");
    }

    /// <summary>Puts the ship at rest at the place and the verger to its right, its nose on the ship, at the end of its wind-up.</summary>
    private static void Throws(FightNode fight, Vec2 ship)
    {
        fight.Place(new ShipState(ship, Vec2.Zero, 0));
        fight.Change(state =>
        {
            var verger = (Enemy)state.Targets[0];
            var windUp = verger.Kind.Thrower!.WindUp;
            var facing = new ShipState(ship + new Vec2(Gap, 0), Vec2.Zero, System.Math.PI);
            return state with { Targets = [verger with { Motion = facing, Gun = new GunState(windUp, 0) }], HostileBranches = [] };
        });
    }
}
