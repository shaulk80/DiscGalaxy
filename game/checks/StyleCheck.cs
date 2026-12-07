using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the art style (decision 0017), run headless by scripts/build.ps1: the ship and gunship sprites at the
/// hull size, the rock texture and the backdrop load, so nothing falls back to code; then it starts the training fight
/// and the gunship fight, as the loadout screen does, and checks that each runs with the sprite painter's background
/// and glow. Run in a window with "-- --shots=&lt;folder&gt;", it also saves a screenshot of each fight, with the
/// gunship moved next to the ship. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class StyleCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string ShotsArgument = "--shots=";

    private const string TrainingFight = "training";

    private const string GunshipFight = "brakk-gunship";

    private const int WarmupFrames = 10;

    /// <summary>Frames the fight runs before it is checked: 0.5 s.</summary>
    private const int RunFrames = 30;

    /// <summary>Where the gunship is moved for a screenshot, from the ship at the arena center.</summary>
    private static readonly Vec2 ShotGunshipSpot = new(260, -120);

    private SubViewport? _screen;

    private string? _shotsFolder;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        _shotsFolder = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(ShotsArgument))?[ShotsArgument.Length..];
        var passed = SpritesLoad() && await TrainingFightRuns() && await GunshipFightRuns();
        GD.Print(passed ? "Style check passed." : "Style check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private static bool SpritesLoad()
    {
        string[] paths = [SpikeSprites.HullPath(SpikeSprites.ShipId, HullSize.Factor), SpikeSprites.HullPath(GunshipFight, HullSize.Factor), SpikeSprites.TexturePath(SpikeSprites.RockId), SpikeSprites.TexturePath(SpikeSprites.BackdropId)];
        var missing = paths.Where(path => SpikeSprites.Texture(path) is null).ToList();
        return CheckTools.Report(missing.Count == 0, missing.Count == 0 ? "The sprites load." : $"Missing sprites: {string.Join(", ", missing)}.");
    }

    private async Task<bool> TrainingFightRuns()
    {
        var fight = await StartFight(TrainingFight);
        var drones = fight?.State?.Targets.OfType<Drone>().Count() ?? 0;
        await SaveShot(TrainingFight);
        return CheckTools.Report(drones > 0, $"Training: {drones} drones.");
    }

    private async Task<bool> GunshipFightRuns()
    {
        var fight = await StartFight(GunshipFight);
        if (fight?.State?.Targets.FirstOrDefault() is not Enemy gunship || gunship.Kind.FrontShield is null)
        {
            return CheckTools.Report(false, "Gunship: the fight holds no gunship with a front shield.");
        }

        fight.Change(state => state with { Targets = [gunship with { Motion = gunship.Motion with { Position = ShotGunshipSpot } }] });
        await SaveShot(GunshipFight);
        return CheckTools.Report(true, "Gunship: the fight holds a gunship with a front shield.");
    }

    /// <summary>The arena on the fight, drawn by the style's painter, after it ran a moment; null when it did not start.</summary>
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
        return CheckTools.Report(fight.State is not null && painted, $"{fightId}: the fight {(fight.State is null ? "did not start" : "runs")}, background and glow {(painted ? "match" : "do not match")} the style.") ? fight : null;
    }

    private async Task SaveShot(string fightId)
    {
        if (_shotsFolder is null)
        {
            return;
        }

        await CheckTools.WaitFrames(this, 2);
        var path = System.IO.Path.Combine(_shotsFolder, $"{fightId}.png");
        var error = _screen!.GetTexture().GetImage().SavePng(path);
        if (error != Error.Ok)
        {
            GD.PushError($"Screenshot {path} not saved: {error}.");
            return;
        }

        GD.Print($"Screenshot {path} saved.");
    }
}
