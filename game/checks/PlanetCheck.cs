using System;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the planet (decision 0070), run headless by scripts/build.ps1: the training fight in the planet's arena, its
/// drones taken out. Left alone, with Ctrl held and without, the ship falls straight at the planet though its nose points aside; it touches it slowly and takes nothing; with W held
/// it dives past its speed limit, and the impact takes hull points that the result screen names. A rocket boat knocked into the planet
/// loses hull points too, and one left above it does not fall onto it (decision 0071). Every surface the planet can have has its picture, and no fight draws the one of the fight before (decision 0073). With
/// "-- --shots=&lt;folder&gt;" it saves the screen on the way. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class PlanetCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    private const string PlanetArena = "planet";

    /// <summary>So many that each surface comes up.</summary>
    private const int SurfaceDraws = 200;

    private const int WarmupFrames = 10;

    private const int FallFrames = 60;

    /// <summary>Pixels the ship falls at least in <see cref="FallFrames"/>.</summary>
    private const double LeastFall = 40;

    /// <summary>The nose while the ship falls: down and to the right.</summary>
    private const double FallHeading = Math.PI / 4;

    /// <summary>Pixels the ship may leave its way straight down while it falls.</summary>
    private const double MostAside = 2;

    private const int TouchFrames = 60;

    private const double TouchSpeed = 80;

    /// <summary>The longest a dive takes to reach the planet.</summary>
    private const int DiveFrames = 240;

    private const double DiveHeight = 1000;

    private const string Boat = "pirate-rocket-boat";

    /// <summary>Pixels between the boat's hull and the surface as it is knocked down, too few to brake in.</summary>
    private const double KnockHeight = 20;

    private const double KnockSpeed = 400;

    private const int KnockFrames = 20;

    private const int LeftAloneFrames = 180;

    public override async void _Ready()
    {
        var screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps(screen);
        CheckTools.SetHeld(Key.Ctrl, false);
        CheckTools.SetHeld(Key.W, false);
        GD.Print(passed ? "Planet check passed." : "Planet check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || fight is null)
        {
            return CheckTools.Report(false, $"{ArenaScenePath} did not load as an arena screen with a Fight node.");
        }

        arena.Setup(null, TrainingFight, arenaId: PlanetArena);
        screen.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        if (ArenaNodes.Find(arena).Value?.Field.Layout?.Planet is not { } planet || fight.State is null)
        {
            return CheckTools.Report(false, $"The arena '{PlanetArena}' draws no planet.");
        }

        fight.Change(started => started with { Targets = [] });
        var passed = SurfacesAreDrawn();
        passed &= await FallsStraight(fight, planet, screen, drifts: true);
        passed &= await FallsStraight(fight, planet, screen, drifts: false);
        passed &= await TouchesSlowly(fight, planet, screen);
        passed &= await DivesInto(fight, planet, screen);
        passed &= await HurtsAnEnemy(fight, planet, screen);
        return passed;
    }

    private static bool SurfacesAreDrawn()
    {
        var surfaces = ArtStore.Current.Planet.Surfaces;
        var missing = surfaces.Where(surface => ArtSprites.Sprite(surface.Sprite) is null).Select(surface => surface.Sprite).ToList();
        var draws = Enumerable.Range(0, SurfaceDraws).Select(_ => SurfaceDraw.Next(surfaces.Count)).ToList();
        var repeats = draws.Zip(draws.Skip(1)).Count(pair => pair.First == pair.Second);
        var isRight = missing.Count == 0 && repeats == 0 && draws.Distinct().Count() == surfaces.Count;
        return CheckTools.Report(isRight, $"{SurfaceDraws} fights draw {draws.Distinct().Count()} of {surfaces.Count} planet surfaces, {repeats} twice in a row; without a picture: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}.");
    }

    private async Task<bool> FallsStraight(FightNode fight, Planet planet, SubViewport screen, bool drifts)
    {
        PlaceAbove(fight, planet, DiveHeight / 2, 0);
        fight.Place(fight.Current.Motion with { Heading = FallHeading });
        var before = Height(fight, planet);
        CheckTools.SetHeld(Key.Ctrl, drifts);
        await CheckTools.WaitPhysicsFrames(this, FallFrames);
        CheckTools.SetHeld(Key.Ctrl, false);
        await Shoot(screen, drifts ? "planet-fall-drift" : "planet-fall");
        var fell = before - Height(fight, planet);
        var aside = Math.Abs(fight.Current.Motion.Position.X - planet.X);
        return CheckTools.Report(fell >= LeastFall && aside <= MostAside, $"{(drifts ? "Drifting" : "With flight assist on")}, the ship fell {fell:0} px toward the planet and {aside:0.0} px aside.");
    }

    private async Task<bool> TouchesSlowly(FightNode fight, Planet planet, SubViewport screen)
    {
        PlaceAbove(fight, planet, TouchSpeed, TouchSpeed);
        var before = fight.Current.Hull;
        await CheckTools.WaitPhysicsFrames(this, TouchFrames);
        await Shoot(screen, "planet-touch");
        var isUnhurt = fight.Current.Hull >= before && fight.State!.Damage.Entries.Count == 0;
        return CheckTools.Report(isUnhurt && Height(fight, planet) < TouchSpeed, $"A slow touch, {Height(fight, planet):0} px above the surface: hull {fight.Current.Hull:0} of {before:0}.");
    }

    private async Task<bool> DivesInto(FightNode fight, Planet planet, SubViewport screen)
    {
        var limit = fight.MaxSpeed ?? 0;
        PlaceAbove(fight, planet, DiveHeight, limit);
        var before = fight.Current.Hull;
        var fastest = 0.0;
        CheckTools.SetHeld(Key.W, true);
        var hit = await CheckTools.WaitUntil(this, fight, DiveFrames, () =>
        {
            fastest = Math.Max(fastest, fight.Current.Motion.Velocity.Length);
            return fight.Current.Hull < before;
        });
        CheckTools.SetHeld(Key.W, false);
        await Shoot(screen, "planet-impact");
        var isNamed = fight.State!.Damage.Entries is [{ } entry] && entry.Source == DamageSource.PlanetImpact && ScreenTexts.SourceName(entry.Source) == "Planet, impact";
        return CheckTools.Report(hit && isNamed && fastest > limit, $"A dive reached {fastest:0} px/s of {limit:0}; the impact left {fight.Current.Hull:0} of {before:0} hull points and is {(isNamed ? "named" : "not named")}.");
    }

    private async Task<bool> HurtsAnEnemy(FightNode fight, Planet planet, SubViewport screen)
    {
        if (DataFiles.LoadEnemies().Value?.Find(Boat) is not { } kind)
        {
            return CheckTools.Report(false, $"The enemy data has no '{Boat}'.");
        }

        var up = new Vec2(1, 0);
        var spot = planet.Shape.Center + (up * (planet.Radius + kind.HullShape.Reach + KnockHeight));
        var knocked = new Enemy(kind, new ShipState(spot, up * -KnockSpeed, up.Angle), kind.HullPoints);
        fight.Place(new ShipState(spot + new Vec2(100, -200), Vec2.Zero, 0));
        fight.Change(running => running with { Targets = [knocked] });
        var crashes = 0;
        void Count(FightStep step) => crashes += step.Crashes.Count;
        fight.Stepped += Count;
        await CheckTools.WaitPhysicsFrames(this, KnockFrames);
        await Shoot(screen, "planet-enemy-impact");
        var hurt = fight.State!.Targets[0].Hull;
        await CheckTools.WaitPhysicsFrames(this, LeftAloneFrames);
        fight.Stepped -= Count;
        await Shoot(screen, "planet-enemy-after");
        var after = fight.State!.Targets[0].Hull;
        return CheckTools.Report(crashes == 1 && hurt < kind.HullPoints && after >= hurt, $"A boat knocked into the planet: {crashes} impact(s), {hurt:0.0} of {kind.HullPoints:0} hull points left, {after:0.0} three seconds later.");
    }

    /// <summary>Puts the ship above the planet on the screen, its nose at it, that far from its surface and flying at it with that speed.</summary>
    private static void PlaceAbove(FightNode fight, Planet planet, double height, double speed)
    {
        var down = new Vec2(0, 1);
        fight.Place(new ShipState(planet.Shape.Center - (down * (planet.Radius + height)), down * speed, down.Angle));
    }

    /// <summary>Pixels from the surface to the ship's center.</summary>
    private static double Height(FightNode fight, Planet planet)
    {
        return (fight.Current.Motion.Position - planet.Shape.Center).Length - planet.Radius;
    }

    private async Task Shoot(SubViewport screen, string name)
    {
        await CheckTools.WaitFrames(this, 1);
        CheckTools.SaveShot(screen, name);
    }
}
