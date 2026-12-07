using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the M5 art spike, run headless by scripts/build.ps1: for each style and hull size of the spike setting
/// it starts the training fight and the gunship fight, as the loadout screen does, and checks that the arena draws
/// with the style's painter, that the fight runs, and that the ship's hull and shield ring, the gunship's hull and front
/// shield and the practice drones grew by the size; in the sprite style, that the sprites load. Run in a window with
/// "-- --shots=&lt;folder&gt;", it also saves a screenshot of each fight, with the gunship moved next to the ship. Exit
/// code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class SpikeCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string ShotsArgument = "--shots=";

    private const string TrainingFight = "training";

    private const string GunshipFight = "brakk-gunship";

    private const int WarmupFrames = 10;

    /// <summary>Frames the fight runs before it is checked: 0.5 s.</summary>
    private const int RunFrames = 30;

    private const double Tolerance = 1e-6;

    /// <summary>Where the gunship is moved for a screenshot, from the ship at the arena center.</summary>
    private static readonly Vec2 ShotGunshipSpot = new(260, -120);

    private SubViewport? _screen;

    private string? _shotsFolder;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        _shotsFolder = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(ShotsArgument))?[ShotsArgument.Length..];
        var passed = await RunSteps();
        SpikeSettings.Style = SpikeStyle.LineArt;
        SpikeSettings.HullSize = 1;
        GD.Print(passed ? "Spike check passed." : "Spike check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        SpikeSettings.HullSize = 1;
        var ship = DataFiles.LoadShip().Value;
        var enemies = DataFiles.LoadEnemies().Value;
        var arena = DataFiles.LoadArena().Value;
        var gunship = enemies?.Find(GunshipFight);
        if (!CheckTools.Report(ship is not null && gunship?.FrontShield is not null && arena is not null, "The ship, enemy and arena data load at size 1, with a gunship that has a front shield."))
        {
            return false;
        }

        var sizes = new SpikeSizes(ship!.HullShape.Reach, ship.Shield.Radius, gunship!.HullShape.Reach, gunship.FrontShield!.Radius, arena!.Drones.Max(drone => drone.Radius));
        foreach (var style in System.Enum.GetValues<SpikeStyle>())
        {
            foreach (var size in SpikeSettings.HullSizes)
            {
                SpikeSettings.Style = style;
                SpikeSettings.HullSize = size;
                if (!SpritesLoad(style, size) || !await TrainingFightGrew(sizes, size) || !await GunshipFightGrew(sizes, size))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>In the sprite style, the ship and gunship sprites of the size, the rock and the backdrop load, so nothing falls back to code.</summary>
    private static bool SpritesLoad(SpikeStyle style, double size)
    {
        if (style != SpikeStyle.Sprites)
        {
            return true;
        }

        string[] paths = [SpikeSprites.HullPath(SpikeSprites.ShipId, size), SpikeSprites.HullPath(GunshipFight, size), SpikeSprites.TexturePath(SpikeSprites.RockId), SpikeSprites.TexturePath(SpikeSprites.BackdropId)];
        var missing = paths.Where(path => SpikeSprites.Texture(path) is null).ToList();
        return CheckTools.Report(missing.Count == 0, $"{Setting(size)}: {(missing.Count == 0 ? "the sprites load" : $"missing {string.Join(", ", missing)}")}.");
    }

    private async Task<bool> TrainingFightGrew(SpikeSizes sizes, double size)
    {
        var fight = await StartFight(TrainingFight);
        var drones = fight?.State?.Targets.OfType<Drone>().ToList() ?? [];
        var largest = drones.Count == 0 ? 0 : drones.Max(drone => drone.Shape.Radius);
        var grown = drones.Count > 0 && Near(largest, sizes.Drone * size) && ShipGrew(fight!, sizes, size);
        await SaveShot(TrainingFight);
        return CheckTools.Report(grown, $"{Setting(size)}, training: {drones.Count} drones, the largest {largest:0.#} px (expected {sizes.Drone * size:0.#}); {ShipSizes(fight)}.");
    }

    private async Task<bool> GunshipFightGrew(SpikeSizes sizes, double size)
    {
        var fight = await StartFight(GunshipFight);
        if (fight?.State?.Targets.FirstOrDefault() is not Enemy gunship || gunship.Kind.FrontShield is not { } shield)
        {
            return CheckTools.Report(false, $"{Setting(size)}, gunship: the fight holds no gunship with a front shield.");
        }

        var reach = gunship.Kind.HullShape.Reach;
        var grown = Near(reach, sizes.Gunship * size) && Near(shield.Radius, sizes.FrontShield * size) && ShipGrew(fight, sizes, size);
        fight.Change(state => state with { Targets = [gunship with { Motion = gunship.Motion with { Position = ShotGunshipSpot } }] });
        await SaveShot(GunshipFight);
        return CheckTools.Report(grown, $"{Setting(size)}, gunship: reach {reach:0.#} px (expected {sizes.Gunship * size:0.#}), front shield {shield.Radius:0.#} px (expected {sizes.FrontShield * size:0.#}); {ShipSizes(fight)}.");
    }

    private static string ShipSizes(FightNode? fight)
    {
        return fight?.ShipData is { } ship ? $"ship reach {ship.HullShape.Reach:0.#} px, shield {ship.Shield.Radius:0.#} px" : "no ship data";
    }

    /// <summary>The arena on the fight, drawn by the picked style's painter, after it ran a moment; null when it did not start.</summary>
    private async Task<FightNode?> StartFight(string fightId)
    {
        _screen!.GetChildren().OfType<ArenaScreen>().ToList().ForEach(old => old.QueueFree());
        await CheckTools.WaitFrames(this, 1);
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || fight is null)
        {
            GD.PushError($"{ArenaScenePath} did not load as an arena screen with a Fight node.");
            return null;
        }

        arena.Setup(null, fightId);
        _screen.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames + RunFrames);
        var glows = arena.GetChildren().OfType<GlowEnvironment>().Any();
        var painted = arena.GetNode<ColorRect>("Background/Fill").Color == StylePainters.Current.Background && glows == StylePainters.Current.Glows;
        return CheckTools.Report(fight.State is not null && painted, $"{Setting(SpikeSettings.HullSize)}, {fightId}: the fight {(fight.State is null ? "did not start" : "runs")}, background and glow {(painted ? "match" : "do not match")} the style.") ? fight : null;
    }

    private static bool ShipGrew(FightNode fight, SpikeSizes sizes, double size)
    {
        return fight.ShipData is { } ship && Near(ship.HullShape.Reach, sizes.Ship * size) && Near(ship.Shield.Radius, sizes.Shield * size);
    }

    private async Task SaveShot(string fightId)
    {
        if (_shotsFolder is null)
        {
            return;
        }

        await CheckTools.WaitFrames(this, 2);
        var path = System.IO.Path.Combine(_shotsFolder, $"{SpikeSettings.Style}-{SpikeSettings.HullSize:0.0}x-{fightId}.png");
        var error = _screen!.GetTexture().GetImage().SavePng(path);
        if (error != Error.Ok)
        {
            GD.PushError($"Screenshot {path} not saved: {error}.");
            return;
        }

        GD.Print($"Screenshot {path} saved.");
    }

    private static string Setting(double size)
    {
        return $"{SpikeSettings.Style} at {size:0.#}x";
    }

    private static bool Near(double actual, double expected)
    {
        return System.Math.Abs(actual - expected) < Tolerance;
    }
}
