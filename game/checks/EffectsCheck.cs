using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the weapons' effects (<see cref="ShotEffects"/>), run headless by scripts/build.ps1: a shot's muzzle
/// flash sits at the muzzle that fired it (the tip of the gun on the ship's pod, the end of a practice turret's barrel) in
/// the colors of who fired it, a heavier shot's flash is larger and a launch's lasts longer, and a missile's exhaust
/// starts behind its tail and fades. Run in a window with "-- --shots=&lt;folder&gt;", it also saves a sheet of the
/// effects (<see cref="EffectsSheet"/>) and four screenshots of the training fight with the ship firing two weapons at
/// once: autocannon and missile, beam and autocannon, wide beam and pulse beam, autocannon and mine layer. Exit code 0 on success. Not exported
/// (export_presets.cfg excludes checks/).
/// </summary>
public partial class EffectsCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string ShotsArgument = "--shots=";

    private const string TrainingFight = "training";

    private const double StepSeconds = 1.0 / 60;

    /// <summary>Fight steps of the missile's flight on the sheet: half a second.</summary>
    private const int TrailSteps = 30;

    private const int WarmupFrames = 10;

    /// <summary>Frames of fire before a screenshot: long enough for a missile to be halfway to its target.</summary>
    private const int FireFrames = 20;

    /// <summary>Where the first drone is moved for the screenshots, from the ship; the mouse follows it on its patrol.</summary>
    private static readonly Vec2 AimOffset = new(220, -90);

    private static readonly Loadout[] FiringLoadouts = [new(CheckTools.BalancedHull, ["autocannon", "missile"]), new(CheckTools.BalancedHull, ["beam", "autocannon"]), new(CheckTools.BalancedHull, ["wide-beam", "pulse-beam"]), new(CheckTools.BalancedHull, ["autocannon", "mine-layer"])];

    /// <summary>A gun pod of a ship at the origin, back and to the right of its center, as the balanced hull's second slot.</summary>
    private static readonly Vec2 ShipPod = new(-15, 18);

    /// <summary>A practice turret of radius 12 east of the ship.</summary>
    private static readonly ITarget Turret = Drone.Start(new DronePlacement(100, 0, 12, 20, Gun: new GunParameters(600, 1, 1.5, 15, 500)));

    private SubViewport? _screen;

    public override async void _Ready()
    {
        var missile = DataFiles.LoadWeapons().Value?.Weapons.Select(weapon => weapon.Missile).OfType<MissileParameters>().FirstOrDefault();
        var passed = CheckTools.Report(missile is not null, "weapons.json has a blast missile.")
            && FlashesSitAtTheMuzzle()
            && ExhaustStartsBehindTheTailAndFades(missile!);
        var shots = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(ShotsArgument))?[ShotsArgument.Length..];
        if (shots is not null && passed)
        {
            _screen = CheckTools.AddGameViewport(this);
            await SaveSheet(missile!, shots);
            foreach (var loadout in FiringLoadouts)
            {
                await SaveFiringShot(loadout, shots);
            }
        }

        GD.Print(passed ? "Effects check passed." : "Effects check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private static bool FlashesSitAtTheMuzzle()
    {
        var effects = new ShotEffects();
        effects.Add(new FiredShot(ShipPod, new Vec2(0, 1), WeaponKind.Cannon, null, 5), Vec2.Zero, [Turret]);
        effects.Add(new FiredShot(Turret.Position, new Vec2(-1, 0), WeaponKind.Cannon, 0, 15), Vec2.Zero, [Turret]);
        effects.Add(new FiredShot(ShipPod, new Vec2(1, 0), WeaponKind.Missile, null, 20), Vec2.Zero, [Turret]);
        var flashes = effects.Flashes;
        var placed = flashes.Count == 3
            && flashes[0].Offset.IsEqualApprox(ShipPod.ToGodot() + new Vector2(0, StylePainter.TurretReach)) && flashes[0].Colors == ShotColors.Player
            && flashes[1].Offset.IsEqualApprox(new Vector2(-12 - StylePainter.GunReach, 0)) && flashes[1].Colors == ShotColors.Hostile
            && flashes[2].Colors == ShotColors.Missile;
        var sized = placed && flashes[1].Size > flashes[0].Size && flashes[2].Duration > flashes[0].Duration;
        effects.Advance(0.1);
        var launchLasts = effects.Flashes.Count == 1 && effects.Flashes[0].Colors == ShotColors.Missile;
        effects.Advance(0.1);
        return CheckTools.Report(placed, "Flashes sit at the tip of the gun on the ship's pod and the turret's barrel end, in the shooter's colors.")
            & CheckTools.Report(sized, "A heavier round's flash is larger; a launch's lasts longer.")
            & CheckTools.Report(launchLasts && effects.IsEmpty, "A round's flash is gone after 0.1 s, a launch's after 0.2 s.");
    }

    private static bool ExhaustStartsBehindTheTailAndFades(MissileParameters weapon)
    {
        var effects = new ShotEffects();
        effects.AddExhaust([new Missile(Vec2.Zero, 0, 1, null, weapon)], [], StepSeconds);
        var puffs = effects.Puffs;
        var behind = puffs.Count > 1 && puffs.All(puff => puff.Position.X < -MissileArt.BodyLength / 2 && Mathf.IsZeroApprox(puff.Position.Y));
        effects.Advance(1);
        return CheckTools.Report(behind, $"A missile flying east leaves {puffs.Count} puffs a step behind its tail.")
            & CheckTools.Report(effects.IsEmpty, "The puffs are gone after a second.");
    }

    private async Task SaveSheet(MissileParameters weapon, string folder)
    {
        var flashes = new ShotEffects();
        flashes.Add(new FiredShot(Vec2.Zero, new Vec2(1, 0), WeaponKind.Cannon, null, 5), Vec2.Zero, []);
        flashes.Add(new FiredShot(Turret.Position, new Vec2(1, 0), WeaponKind.Cannon, 0, 25), Vec2.Zero, [Turret]);
        flashes.Add(new FiredShot(Vec2.Zero, new Vec2(1, 0), WeaponKind.Missile, null, weapon.Damage), Vec2.Zero, []);
        var trail = new ShotEffects();
        var missile = new Missile(new Vec2(150, 600), -0.5, 1, null, weapon);
        for (var step = 0; step < TrailSteps; step++)
        {
            missile = missile with { Position = missile.Position + (missile.Velocity * StepSeconds), Heading = missile.Heading + 0.03 };
            trail.AddExhaust([missile], [], StepSeconds);
            trail.Advance(StepSeconds);
        }

        var sheet = new EffectsSheet { Flashes = flashes.Flashes, Puffs = trail.Puffs, Missile = missile };
        var holder = new Node();
        holder.AddChild(new GlowEnvironment());
        holder.AddChild(sheet);
        _screen!.AddChild(holder);
        await CheckTools.WaitFrames(this, 3);
        Save(folder, "effects");
        holder.QueueFree();
        await CheckTools.WaitFrames(this, 1);
    }

    /// <summary>The training fight with both slots of the loadout firing at the first drone, moved in front of the ship.</summary>
    private async Task SaveFiringShot(Loadout loadout, string folder)
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || fight is null)
        {
            GD.PushError($"{ArenaScenePath} did not load as an arena screen with a Fight node.");
            return;
        }

        arena.Setup(loadout, TrainingFight);
        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var aim = fight.State!.Ship.Motion.Position + AimOffset;
        fight.Change(state => state with { Targets = [.. state.Targets.Select((target, index) => index == 0 ? Moved(target, aim) : target)] });
        CheckTools.PressAndRelease(_screen, Key.Key2, alt: true);
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.AimAt(this, _screen, () => fight.State!.Targets[0].Position, FireFrames);
        Save(folder, $"fire-{string.Join("-", loadout.Slots)}");
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        arena.QueueFree();
        await CheckTools.WaitFrames(this, 1);
    }

    private static ITarget Moved(ITarget target, Vec2 spot)
    {
        return target is Drone drone ? drone with { Offset = spot - drone.Placement.Start, Position = spot } : target;
    }

    private void Save(string folder, string name)
    {
        var path = System.IO.Path.Combine(folder, $"{name}.png");
        var error = _screen!.GetTexture().GetImage().SavePng(path);
        CheckTools.Report(error == Error.Ok, error == Error.Ok ? $"Screenshot {path} saved." : $"Screenshot {path} not saved: {error}.");
    }
}
