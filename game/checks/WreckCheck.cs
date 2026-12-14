using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using DiscGalaxy.Game.Tools;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the wrecks (<see cref="ShardLayout"/>), run headless by scripts/build.ps1: every hull the bake renders
/// for the game (game/art/source/subjects.json) breaks into at least four pieces that together cover its hull exactly,
/// for several breaks, so a wreck is the whole sprite and nothing more. Run in a window with "-- --shots=&lt;folder&gt;",
/// it also saves a sheet of each hull's wreck from the break to fading out. Exit code 0 on success. Not exported
/// (export_presets.cfg excludes checks/).
/// </summary>
public partial class WreckCheck : Node
{
    private const string ShotsArgument = "--shots=";

    private const int FewestPieces = 4;

    /// <summary>The pieces' area may differ from the hull's by this share at most.</summary>
    private const double AreaTolerance = 0.005;

    /// <summary>The breaks each hull is checked with.</summary>
    private static readonly ulong[] Seeds = [1, 77, 4242, 90210];

    public override async void _Ready()
    {
        var subjects = BakeSubjects.Load(ArtPaths.Subjects);
        if (subjects.Value is null)
        {
            CheckTools.Report(false, subjects.Error!);
            GetTree().Quit(1);
            return;
        }

        var rows = subjects.Value.Hulls.Where(subject => !subject.IsCandidate).Select(Row).ToList();
        var passed = rows.Count > 0 && rows.All(row => row is not null);
        var shots = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(ShotsArgument))?[ShotsArgument.Length..];
        if (shots is not null && passed)
        {
            await SaveSheet([.. rows.OfType<SheetRow>()], shots);
        }

        GD.Print(passed ? "Wreck check passed." : "Wreck check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    /// <summary>The hull's row for the sheet when its pieces cover it for every break; null otherwise.</summary>
    private static SheetRow? Row(HullSubject subject)
    {
        var hull = BakeHulls.Find(subject);
        if (hull.Value is null)
        {
            CheckTools.Report(false, $"{subject.Id}: {hull.Error}");
            return null;
        }

        var corners = BakeHulls.Corners(hull.Value.Shape);
        var area = hull.Value.Shape.Area;
        var covers = true;
        foreach (var seed in Seeds)
        {
            var shards = ShardLayout.For(corners, seed);
            var pieces = shards.Sum(shard => new Polygon([.. shard.Piece.Select(corner => corner.ToCore())]).Area);
            var share = System.Math.Abs(pieces - area) / area;
            covers &= CheckTools.Report(shards.Count >= FewestPieces && share <= AreaTolerance, $"{subject.Id}, break {seed}: {shards.Count} pieces cover {pieces / area:P2} of the hull.");
        }

        var ship = DataFiles.LoadHulls().Value?.Find(subject.Id) is not null;
        return covers ? new SheetRow(subject.Id, (float)hull.Value.Shape.Reach, ShardLayout.For(corners, Seeds[0]), ship) : null;
    }

    private async Task SaveSheet(SheetRow[] rows, string folder)
    {
        var screen = CheckTools.AddGameViewport(this);
        screen.AddChild(new GlowEnvironment());
        screen.AddChild(new WreckSheet { Rows = rows });
        await CheckTools.WaitFrames(this, 3);
        var path = System.IO.Path.Combine(folder, "wrecks.png");
        var error = screen.GetTexture().GetImage().SavePng(path);
        CheckTools.Report(error == Error.Ok, error == Error.Ok ? $"Screenshot {path} saved." : $"Screenshot {path} not saved: {error}.");
    }
}
