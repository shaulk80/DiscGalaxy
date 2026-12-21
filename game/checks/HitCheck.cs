using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the hits and kills (<see cref="HitEffects"/>), run headless by scripts/build.ps1: a round on a hull
/// flashes it and throws sparks off it, farther for a heavier round; a beam's hit flashes the hull with no sparks; a
/// hit on an enemy's shield ripples where it struck, in the enemy's frame, with no sparks; sparks off the wall fly
/// inward; a kill bursts over its wreck, sized by its hull; a blast is a shockwave of its radius; all of it is gone
/// once its time is up. Run in a window with "-- --shots=&lt;folder&gt;", it also saves a sheet of the effects as
/// they age (<see cref="HitSheet"/>). Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class HitCheck : Node
{
    private const string ShotsArgument = "--shots=";

    private const string GunshipId = "brakk-gunship";

    /// <summary>The gunship faces south for the shield hits.</summary>
    private const double Heading = Mathf.Pi / 2;

    /// <summary>Radians off the nose of the second shield hit.</summary>
    private const double Aside = 0.5;

    /// <summary>A drone of radius 12 east of the origin, and a larger one of radius 30 north of it.</summary>
    private static readonly ITarget[] Drones = [Drone.Start(new DronePlacement(100, 0, 12, 20)), Drone.Start(new DronePlacement(0, -200, 30, 20))];

    public override async void _Ready()
    {
        var gunship = DataFiles.LoadEnemies().Value?.Find(GunshipId);
        var passed = CheckTools.Report(gunship?.FrontShield is not null, $"The enemy data has '{GunshipId}' with a front shield.")
            && HullHitsSparkOffTheHull()
            && ShieldHitsRippleWhereTheyStruck(gunship!)
            && KillsBurstBySize();
        var shots = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(ShotsArgument))?[ShotsArgument.Length..];
        if (shots is not null && passed)
        {
            await SaveSheet(shots);
        }

        GD.Print(passed ? "Hit check passed." : "Hit check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private static bool HullHitsSparkOffTheHull()
    {
        var effects = new HitEffects();
        effects.Add(Hit(new Vec2(88, 0), HitTarget.Target, 0, WeaponKind.Cannon, 5), Drones);
        effects.Add(Hit(new Vec2(88, 0), HitTarget.Target, 0, WeaponKind.Cannon, 25), Drones);
        effects.Add(Hit(new Vec2(0, -170), HitTarget.Target, 1, WeaponKind.Beam, 1), Drones);
        effects.Add(Hit(new Vec2(0, 1000), HitTarget.Wall, null, WeaponKind.Cannon, 15), Drones);
        var sparks = effects.Sparks;
        var off = sparks.Count == 3 && sparks[0].Normal.IsEqualApprox(Vector2.Left) && sparks[2].Normal.IsEqualApprox(Vector2.Up);
        var heavier = off && sparks[1].Mark.Size > sparks[0].Mark.Size;
        var flashed = effects.IsFlashing(0) && effects.IsFlashing(1);
        effects.Advance(1);
        return CheckTools.Report(off, "Rounds throw sparks off the hull and in from the wall; a beam's hit throws none.")
            & CheckTools.Report(heavier, "A 25-damage round's sparks fly farther than a 5-damage round's.")
            & CheckTools.Report(flashed, "Rounds and the beam flash the hull they hit.")
            & CheckTools.Report(effects.IsEmpty, "Sparks and flashes are gone after a second.");
    }

    private static bool ShieldHitsRippleWhereTheyStruck(EnemyKind kind)
    {
        // Facing south, the nose is straight below the enemy; the second hit is 0.5 rad off it, toward the enemy's right.
        var enemy = Enemy.Start(kind, Vec2.Zero) with { Motion = new ShipState(Vec2.Zero, Vec2.Zero, Heading) };
        var nose = OutlineArc.At(kind.HullShape, 0) ?? Vec2.Zero;
        var side = OutlineArc.At(kind.HullShape, Aside) ?? Vec2.Zero;
        var effects = new HitEffects();
        effects.Add(Hit(nose.Rotated(Heading), HitTarget.Shield, 0, WeaponKind.Cannon, 25), [enemy]);
        effects.Add(Hit(side.Rotated(Heading), HitTarget.Shield, 0, WeaponKind.Missile, 20), [enemy]);
        var ripples = effects.Ripples.On(0).ToList();
        var placed = ripples.Count == 2 && Mathf.IsZeroApprox(ripples[0].Angle) && Mathf.IsEqualApprox(ripples[1].Angle, (float)Aside);
        var bare = effects.Sparks.Count == 0 && effects.IsShieldFlashing(0) && !effects.IsFlashing(0);
        effects.Advance(ShieldRipples.Seconds);
        return CheckTools.Report(placed, "Shield hits ripple at their angle from the enemy's heading: on the nose, and half a radian off it.")
            & CheckTools.Report(bare, "A shield hit flashes the shield, not the hull, and throws no sparks.")
            & CheckTools.Report(effects.IsEmpty, $"Ripples are gone after {ShieldRipples.Seconds} s.");
    }

    private static bool KillsBurstBySize()
    {
        ITarget[] broken = [.. Drones.Select(drone => drone.Damaged(drone.Hull))];
        var effects = new HitEffects();
        effects.Add(Hit(new Vec2(88, 0), HitTarget.Target, 0, WeaponKind.Cannon, 5, broke: true), broken);
        effects.Add(Hit(new Vec2(0, -170), HitTarget.Target, 1, WeaponKind.Missile, 20, broke: true), broken);
        effects.Add(new Blast(new Vec2(0, -150), 50));
        var bursts = effects.Explosions;
        var sized = effects.Wrecks.Count == 2 && bursts.Count == 2 && Mathf.IsEqualApprox(bursts[0].Mark.Size, 12) && Mathf.IsEqualApprox(bursts[1].Mark.Size, 30);
        var blast = effects.Blasts.Count == 1 && Mathf.IsEqualApprox(effects.Blasts[0].Size, 50);
        effects.Advance(HitEffects.WreckSeconds);
        return CheckTools.Report(sized, "Each kill bursts over its wreck, as large as its hull: 12 and 30 px.")
            & CheckTools.Report(blast, "A blast is a shockwave of its radius, 50 px.")
            & CheckTools.Report(effects.IsEmpty, $"Bursts, wrecks and shockwaves are gone after {HitEffects.WreckSeconds} s.");
    }

    private static ShotHit Hit(Vec2 position, HitTarget target, int? index, WeaponKind weapon, double damage, bool broke = false)
    {
        return new ShotHit(position, target, index, broke, weapon, damage);
    }

    private async Task SaveSheet(string folder)
    {
        var screen = CheckTools.AddGameViewport(this);
        screen.AddChild(new GlowEnvironment());
        screen.AddChild(new HitSheet());
        await CheckTools.WaitFrames(this, 3);
        var path = System.IO.Path.Combine(folder, "hits.png");
        var error = screen.GetTexture().GetImage().SavePng(path);
        CheckTools.Report(error == Error.Ok, error == Error.Ok ? $"Screenshot {path} saved." : $"Screenshot {path} not saved: {error}.");
    }
}
