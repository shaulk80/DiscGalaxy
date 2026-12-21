using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the pirate rocket boat's fight (decision 0047), run headless by scripts/build.ps1: the arena is set up
/// with that fight of fights.json, as the loadout screen's fight list does, and the ship waits at its start. The boat
/// must wind up and launch a pair of missiles that take hull from the still ship; its wind-up, the launch, the bursts
/// and the hits must ask for their sounds. Then missiles are put where the check needs them: one out of view must have
/// a dart at the screen's edge, one behind an asteroid must burst on it, and one in the line of fire must be shot down
/// by the autocannon, both without harm to the ship. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class RocketBoatCheck : Node
{
    private const string BoatFight = "pirate-rocket-boat";

    private const string PointersPath = "Hud/Missiles";

    /// <summary>The hull whose starting weapon in slot 1 is the autocannon.</summary>
    private const string Hull = "balanced";

    /// <summary>Upper limit for the boat to come in, wind up and hit the ship: 20 s.</summary>
    private const int MaxSalvoFrames = 1200;

    /// <summary>Upper limit for a missile the check placed to meet what it must meet: 5 s.</summary>
    private const int MaxMissileFrames = 300;

    /// <summary>Frames to wait for the HUD to show a change in the fight.</summary>
    private const int HudFrames = 3;

    /// <summary>How long the mouse is kept on the line to the missile: 0.5 s, by which the first rounds have met it.</summary>
    private const int AimFrames = 30;

    /// <summary>Pixels a missile starts away from what it flies at.</summary>
    private const double MissileGap = 300;

    /// <summary>Pixels from the ship to a missile above it that is out of view (the view is 720 px high).</summary>
    private const double OutOfViewDistance = 700;

    /// <summary>Frames between two screenshots of the salvo, taken only when a folder for them is given.</summary>
    private const int ShotEvery = 20;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Rocket boat check passed." : "Rocket boat check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var check = await HullCheckFight.Start(this, _screen!, Hull, fightId: BoatFight);
        var pointers = check?.Fight.GetParent()?.GetNodeOrNull<MissilePointers>(PointersPath);
        if (check?.Fight.State?.Targets is not [Enemy { Kind.Launcher: { } launcher }] || pointers is null)
        {
            return CheckTools.Report(false, $"The {BoatFight} fight must hold one enemy with a launcher, and the arena {PointersPath}.");
        }

        return await APairHitsTheStillShip(check.Fight, launcher)
            && check.Sounds.Report("its wind-up, launch and bursts", FightSounds.WindUp, FightSounds.Missile, FightSounds.Blast, FightSounds.ShipHullHit)
            && await AMissileOutOfViewHasADart(check.Fight, launcher, pointers)
            && await AnAsteroidStopsAMissile(check.Fight, launcher)
            && await ARoundShootsAMissileDown(check.Fight, launcher);
    }

    private async Task<bool> APairHitsTheStillShip(FightNode fight, LauncherParameters launcher)
    {
        var full = fight.Current.Hull;
        var glowSeen = false;
        var inFlight = 0;
        var frames = 0;
        while (frames < MaxSalvoFrames && fight.Current.Hull == full)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            glowSeen |= fight.State!.Targets[0].WindUpFraction > 0;
            inFlight = System.Math.Max(inFlight, fight.State.HostileMissiles.Count);
            frames++;
            if (glowSeen && frames % ShotEvery == 0)
            {
                CheckTools.SaveShot(_screen!, $"rocket-boat-{frames}");
            }
        }

        var passed = glowSeen && inFlight == launcher.Shots && fight.Current.Hull < full;
        return CheckTools.Report(passed, $"In {frames} frames: wind-up {(glowSeen ? "seen" : "missing")}, {inFlight} missiles in flight at once, ship hull {fight.Current.Hull:0}/{full:0}.");
    }

    private async Task<bool> AMissileOutOfViewHasADart(FightNode fight, LauncherParameters launcher, MissilePointers pointers)
    {
        var ship = fight.Current.Motion.Position;
        Place(fight, launcher, ship, ship - new Vec2(0, OutOfViewDistance), Mathf.Pi / 2);
        await CheckTools.WaitFrames(this, HudFrames);
        CheckTools.SaveShot(_screen!, "rocket-boat-dart");
        var outOfView = pointers.Pointing;

        Place(fight, launcher, ship, ship + new Vec2(MissileGap, 0), Mathf.Pi);
        await CheckTools.WaitFrames(this, HudFrames);
        return CheckTools.Report(outOfView == 1 && pointers.Pointing == 0, $"Darts at the screen's edge: {outOfView} for a missile out of view, {pointers.Pointing} for one in view.");
    }

    /// <summary>The ship and the missile on two sides of the arena's first asteroid.</summary>
    private async Task<bool> AnAsteroidStopsAMissile(FightNode fight, LauncherParameters launcher)
    {
        var rock = DataFiles.LoadArena().Value!.Asteroids[0].Shape;
        var away = new Vec2(rock.Radius + MissileGap, 0);
        Place(fight, launcher, rock.Center - away, rock.Center + away, Mathf.Pi);
        return await TheMissileEndsWithoutHarm(fight, "an asteroid between");
    }

    /// <summary>The missile flies at the ship along the turret's line of fire, with the left button held.</summary>
    private async Task<bool> ARoundShootsAMissileDown(FightNode fight, LauncherParameters launcher)
    {
        Place(fight, launcher, Vec2.Zero, new Vec2(MissileGap, 0), Mathf.Pi);
        var shotDown = 0;
        void Count(FightStep step) => shotDown += step.ShotDown.Count;
        fight.Stepped += Count;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.AimAt(this, _screen!, () => new Vec2(MissileGap, 0), AimFrames);
        var ended = await TheMissileEndsWithoutHarm(fight, "the autocannon firing at it");
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        fight.Stepped -= Count;
        return ended && CheckTools.Report(shotDown == 1, $"{shotDown} missile shot down.");
    }

    /// <summary>The ship at rest, one missile, and the boat on a long cooldown, so nothing else happens.</summary>
    private static void Place(FightNode fight, LauncherParameters launcher, Vec2 ship, Vec2 missile, double heading)
    {
        fight.Place(new ShipState(ship, Vec2.Zero, 0));
        fight.Change(state =>
        {
            var boat = (Enemy)state.Targets[0] with { Gun = new GunState(0, 60) };
            var placed = new HostileMissile(missile, heading, launcher.FlightSeconds, launcher.MissileHull, launcher, boat.Source(ShipAttack.Missile), 0);
            return state with { Targets = [boat], HostileMissiles = [placed] };
        });
    }

    private async Task<bool> TheMissileEndsWithoutHarm(FightNode fight, string how)
    {
        var before = fight.Current.Hull;
        var frames = 0;
        while (frames < MaxMissileFrames && fight.State!.HostileMissiles.Any())
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            frames++;
        }

        var passed = !fight.State!.HostileMissiles.Any() && fight.Current.Hull == before;
        return CheckTools.Report(passed, $"A missile with {how}: gone after {frames} frames, ship hull {before:0} -> {fight.Current.Hull:0}.");
    }
}
