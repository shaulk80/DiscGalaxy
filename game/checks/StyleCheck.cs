using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the art style (decision 0017), run headless by scripts/build.ps1: the sprites of the ship, the practice
/// drone and turret, every enemy and every kind of debris in the data, the rock texture and the backdrop load, so nothing falls back to
/// code; then it starts every fight in the data, as the loadout screen does, and checks that each runs with the sprite
/// painter's background and glow, and the training fight in every arena, whose asteroids and debris must be the ones drawn. Run in a window with "-- --shots=&lt;folder&gt;", it also saves a screenshot of each
/// fight, with the turret or the enemies moved next to the ship and hulls at several stages of damage, so the burn
/// marks show, and two of the ship next to the wall and between asteroids, one of each arena, zoomed out, and one of each big wreck of the debris. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class StyleCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string ShotsArgument = "--shots=";

    private const string TrainingFight = "training";

    private const int WarmupFrames = 10;

    /// <summary>Frames the fight runs before it is checked: 0.5 s.</summary>
    private const int RunFrames = 30;

    /// <summary>Where the first enemy is moved for a screenshot, from the ship at the arena center; the others follow below it.</summary>
    private static readonly Vec2 ShotEnemySpot = new(260, -120);

    private static readonly Vec2 ShotEnemyStep = new(0, 100);

    /// <summary>Where the ship is moved for the screenshot of the wall: 120 px inside it, east of the arena's center.</summary>
    private static readonly Vec2 ShotWallSpot = new(2380, -150);

    /// <summary>Where the ship is moved for the screenshot of the asteroids: between two of them.</summary>
    private static readonly Vec2 ShotRockSpot = new(900, -60);

    /// <summary>Debris larger than this gets its own screenshot, with the ship this far below its rim.</summary>
    private const double ShotWreckRadius = 100;

    private const double ShotWreckGap = 60;

    /// <summary>Where the turret is moved for a screenshot.</summary>
    private static readonly Vec2 ShotTurretSpot = new(-230, 160);

    /// <summary>The hull left of the targets in a screenshot, in turn: past four burn marks (with embers), two, one, then whole.</summary>
    private static readonly double[] ShotConditions = [0.15, 0.5, 0.7, 1];

    /// <summary>The ship's hull left in a screenshot: two burn marks.</summary>
    private const double ShotShipCondition = 0.5;

    private SubViewport? _screen;

    private string? _shotsFolder;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        _shotsFolder = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(ShotsArgument))?[ShotsArgument.Length..];
        var passed = SpritesLoad() && await TrainingFightRuns() && await EnemyFightsRun() && await ArenasRun();
        GD.Print(passed ? "Style check passed." : "Style check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private static bool SpritesLoad()
    {
        var hulls = DataFiles.LoadHulls().Value?.Hulls.Select(hull => hull.Id) ?? [];
        var enemies = DataFiles.LoadEnemies().Value?.Enemies.Select(kind => kind.Id) ?? [];
        var debris = DataFiles.LoadDebris().Value?.Kinds.Select(kind => kind.Id) ?? [];
        string[] ids = [.. hulls, .. debris, ArtSprites.DroneId, ArtSprites.TurretId, ArtSprites.RockId, ArtSprites.BackdropId, .. enemies];
        var missing = ids.Where(id => ArtSprites.Sprite(id) is null).Select(ArtSprites.Path).ToList();
        return CheckTools.Report(missing.Count == 0, missing.Count == 0 ? "The sprites load." : $"Missing sprites: {string.Join(", ", missing)}.");
    }

    private async Task<bool> TrainingFightRuns()
    {
        var fight = await StartFight(TrainingFight);
        var drones = fight?.State?.Targets.OfType<Drone>().ToList() ?? [];
        fight?.Change(state => state with { Ship = Damaged(state.Ship), Targets = [.. drones.Select(Posed)] });
        await SaveShot(TrainingFight);
        await SaveShipShot(fight, ShotWallSpot, "wall");
        await SaveShipShot(fight, ShotRockSpot, "rocks");
        return CheckTools.Report(drones.Count > 0, $"Training: {drones.Count} drones.");
    }

    /// <summary>Every fight in the data but the training, each with at least one enemy.</summary>
    private async Task<bool> EnemyFightsRun()
    {
        var list = DataFiles.LoadFightList();
        if (list.Value is null)
        {
            return CheckTools.Report(false, $"Fights: {list.Error}");
        }

        var passed = true;
        foreach (var plan in list.Value.Fights.Where(plan => plan.Id != TrainingFight))
        {
            passed &= await EnemyFightRuns(plan.Id);
        }

        return passed;
    }

    private async Task<bool> ArenasRun()
    {
        var arenas = DataFiles.LoadArenas();
        if (arenas.Value is null)
        {
            return CheckTools.Report(false, $"Arenas: {arenas.Error}");
        }

        var passed = true;
        foreach (var arena in arenas.Value.Arenas)
        {
            passed &= await ArenaRuns(arena);
        }

        return passed;
    }

    private async Task<bool> ArenaRuns(ArenaLayout arena)
    {
        var fight = await StartFight(TrainingFight, arena.Id);
        var field = fight is null ? null : ArenaNodes.Find(fight.GetParent<ArenaScreen>()).Value?.Field;
        var drawn = field?.Layout;
        var loose = field?.Loose.Pieces.Count;
        await ZoomOut();
        await SaveShot(arena.Id);
        foreach (var (index, wreck) in arena.Pieces.Where(piece => piece.Around.Radius > ShotWreckRadius).Index())
        {
            await SaveShipShot(fight, wreck.Position + new Vec2(0, wreck.Around.Radius + ShotWreckGap), $"{arena.Id}-wreck-{index + 1}");
        }

        return CheckTools.Report(drawn?.Id == arena.Id && drawn.Asteroids.Count == arena.Asteroids.Count && drawn.Pieces.Count == arena.Pieces.Count && loose == arena.LoosePieces.Count, $"{arena.Id}: {drawn?.Id} drawn with {drawn?.Asteroids.Count} asteroids, {drawn?.Pieces.Count} pieces of fixed debris and {loose} of loose.");
    }

    /// <summary>Turns the wheel to the widest view, so a screenshot shows more of the arena.</summary>
    private async Task ZoomOut()
    {
        foreach (var _ in ArtStore.Current.Zoom.Levels.Skip(1))
        {
            _screen!.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Pressed = true });
        }

        await CheckTools.WaitFrames(this, RunFrames * 2);
    }

    private async Task<bool> EnemyFightRuns(string fightId)
    {
        var fight = await StartFight(fightId);
        var enemies = fight?.State?.Targets.OfType<Enemy>().ToList() ?? [];
        fight?.Change(state => state with { Ship = Damaged(state.Ship), Targets = [.. enemies.Select(Posed)] });
        await SaveShot(fightId);
        var kinds = string.Join(", ", enemies.Select(enemy => enemy.Kind.Id).Distinct());
        return CheckTools.Report(enemies.Count > 0, $"{fightId}: {enemies.Count} enemies ({kinds}).");
    }

    private static Ship Damaged(Ship ship)
    {
        return ship with { Hull = ship.Hull * ShotShipCondition };
    }

    /// <summary>An enemy next to the ship for the screenshot, at a stage of damage by its place in the fight.</summary>
    private static ITarget Posed(Enemy enemy, int index)
    {
        var motion = enemy.Motion with { Position = ShotEnemySpot + (ShotEnemyStep * index) };
        return enemy with { Motion = motion, Hull = enemy.FullHull * ShotCondition(index) };
    }

    /// <summary>A drone at a stage of damage by its place; the turret also moved next to the ship.</summary>
    private static ITarget Posed(Drone drone, int index)
    {
        var damaged = drone with { Hull = drone.FullHull * ShotCondition(index) };
        return drone.Placement.Gun is null ? damaged : damaged with { Offset = ShotTurretSpot - drone.Placement.Start, Position = ShotTurretSpot };
    }

    private static double ShotCondition(int index)
    {
        return ShotConditions[index % ShotConditions.Length];
    }

    /// <summary>The arena on the fight, drawn by the style's painter, after it ran a moment; null when it did not start.</summary>
    private async Task<FightNode?> StartFight(string fightId, string? arenaId = null)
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

        arena.Setup(null, fightId, arenaId: arenaId);
        _screen.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames + RunFrames);
        var glows = arena.GetChildren().OfType<GlowEnvironment>().Any();
        var painted = arena.GetNode<ColorRect>("Background/Fill").Color == StylePainters.Current.Background && glows == StylePainters.Current.Glows;
        return CheckTools.Report(fight.State is not null && painted, $"{fightId}: the fight {(fight.State is null ? "did not start" : "runs")}, background and glow {(painted ? "match" : "do not match")} the style.") ? fight : null;
    }

    /// <summary>A screenshot with the ship moved to the spot.</summary>
    private async Task SaveShipShot(FightNode? fight, Vec2 spot, string name)
    {
        fight?.Change(state => state with { Ship = state.Ship with { Motion = state.Ship.Motion with { Position = spot } } });
        await SaveShot(name);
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
