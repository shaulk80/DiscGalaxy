using System.Linq;
using DiscGalaxy.Core;
using DiscGalaxy.Game.Tools;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// Check of the art pipeline (docs/art-pipeline.md), run headless by scripts/build.ps1: each hull sprite the bake makes
/// for the game (game/art/source/subjects.json, candidates left out) fits its hull in the data (<see cref="SpriteFit"/>):
/// the size the cut gives it, nothing opaque outside the outline, the inside painted. It fails when a hull changes in
/// the data and its sprite is not cut again. It also measures an all-white, an all-clear and an all-black sprite, which
/// must fail, so the check itself cannot pass by measuring nothing. Exit code 0 on success. Not exported (export_presets.cfg excludes
/// checks/).
/// </summary>
public partial class SpriteFitCheck : Node
{
    public override void _Ready()
    {
        var subjects = BakeSubjects.Load(ArtPaths.Subjects);
        var passed = subjects.Value is { } list
            ? SpritesFit(list) & MisfitsCaught()
            : CheckTools.Report(false, subjects.Error!);
        GD.Print(passed ? "Sprite fit check passed." : "Sprite fit check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private static bool SpritesFit(BakeSubjects subjects)
    {
        var results = subjects.Hulls.Where(subject => !subject.IsCandidate).Select(SpriteFits).ToList();
        return CheckTools.Report(results.Count > 0 && results.All(fits => fits), $"{results.Count(fits => fits)} of {results.Count} hull sprites fit their hulls.");
    }

    private static bool SpriteFits(HullSubject subject)
    {
        var hull = BakeHulls.Find(subject);
        var path = ArtPaths.Game(ArtSprites.Path(subject.Id));
        var sprite = Image.LoadFromFile(path);
        if (hull.Value is null || sprite is null || sprite.IsEmpty())
        {
            return CheckTools.Report(false, $"{subject.Id}: {hull.Error ?? $"{path} is missing; run the bake's cut step"}.");
        }

        var fit = SpriteFit.Measure(sprite, hull.Value.Shape);
        return CheckTools.Report(fit.Value?.Fits ?? false, $"{subject.Id}: {fit.Value?.Summary ?? fit.Error}.");
    }

    /// <summary>The ship's hull with an all-white, an all-clear and an all-black sprite of the right size: none may fit.</summary>
    private static bool MisfitsCaught()
    {
        var ship = DataFiles.LoadShip();
        if (ship.Value is null)
        {
            return CheckTools.Report(false, $"Misfits: {ship.Error ?? "no ship data"}.");
        }

        var hull = ship.Value.HullShape;
        var white = Measure(hull, Colors.White);
        var clear = Measure(hull, Colors.Transparent);
        var black = Measure(hull, Colors.Black);
        var caught = white is { Fits: false, Outside: > 0 } && clear is { Fits: false, Empty: > 0 } && black is { Fits: false, Empty: > 0 };
        return CheckTools.Report(caught, $"Misfits: an all-white sprite has {white?.Outside} px outside the hull; an all-clear one leaves {clear?.EmptyShare:P0} of it empty, an all-black one {black?.EmptyShare:P0}; {(caught ? "all caught" : "not all caught")}.");
    }

    private static SpriteFit? Measure(Polygon hull, Color fill)
    {
        var size = SpriteCutter.SpriteSize(SpriteFrame.Bounds(BakeHulls.Corners(hull)));
        var sprite = Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rgba8);
        sprite.Fill(fill);
        return SpriteFit.Measure(sprite, hull).Value;
    }
}
