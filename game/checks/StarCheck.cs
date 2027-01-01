using System;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the star (decision 0072), run headless by scripts/build.ps1: the rocket boat's fight in the star's arena. The ship
/// starts where the arena says and the boat around it, clear of the heat; the ship held in the heat is burned about three times a second, which the
/// result screen names, and hears it roar, the shield takes a pulse, and off the rim nothing burns; the boat put into the heat loses hull points and flies
/// out of it. With "-- --shots=&lt;folder&gt;" it saves the screen on the way. Exit code 0 on success. Not exported
/// (export_presets.cfg excludes checks/).
/// </summary>
public partial class StarCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string BoatFight = "pirate-rocket-boat";

    private const string StarArena = "star";

    private const int Seed = 7;

    private const int WarmupFrames = 10;

    /// <summary>One second of the fight.</summary>
    private const int BurnFrames = 60;

    /// <summary>Pixels from the rim to the ship in the heat, or outside it.</summary>
    private const double OffTheRim = 60;

    /// <summary>Pixels from the rim to the boat put into the heat.</summary>
    private const double BoatDepth = 150;

    /// <summary>The longest the boat may take to get out.</summary>
    private const int EscapeFrames = 240;

    private SoundPlayer? _sounds;

    public override async void _Ready()
    {
        var screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps(screen);
        CheckTools.SetHeld(Key.S, false);
        CheckTools.SetMouseHeld(MouseButton.Right, false);
        GD.Print(passed ? "Star check passed." : "Star check FAILED.");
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

        arena.Setup(null, BoatFight, Seed, arenaId: StarArena);
        screen.AddChild(arena);
        if (ArenaNodes.Find(arena).Value?.Field.Layout is not { Star: { } star } layout || fight.State is null)
        {
            return CheckTools.Report(false, $"The arena '{StarArena}' draws no star.");
        }

        var passed = StartsAroundTheShip(fight, layout, star);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        await Shoot(screen, "star-start");
        _sounds = arena.Sounds;
        var boat = fight.State.Targets[0];
        fight.Change(started => started with { Targets = [] });
        CheckTools.SetHeld(Key.S, true);
        passed &= await Burns(fight, star, screen, -OffTheRim, isHot: false);
        passed &= await Burns(fight, star, screen, OffTheRim, isHot: true);
        passed &= await ShieldTakesAPulse(fight, star, screen);
        CheckTools.SetHeld(Key.S, false);
        passed &= await BoatGetsOut(fight, star, boat, screen);
        return passed;
    }

    private static bool StartsAroundTheShip(FightNode fight, ArenaLayout layout, Star star)
    {
        var ship = fight.Current.Motion.Position;
        var boat = fight.State!.Targets[0].Position;
        var distance = (boat - ship).Length;
        var isRight = ship == layout.ShipStart && distance >= layout.Start!.Nearest && star.DamageAt(boat) == 0 && star.DamageAt(ship) == 0;
        return CheckTools.Report(isRight, $"The ship starts at ({ship.X:0}, {ship.Y:0}), the boat {distance:0} px from it at ({boat.X:0}, {boat.Y:0}).");
    }

    /// <summary>Holds the ship that deep in the heat for a second, on its brake against the pull.</summary>
    private async Task<bool> Burns(FightNode fight, Star star, SubViewport screen, double depth, bool isHot)
    {
        Place(fight, star, depth);
        var before = fight.Current.Hull;
        var pulses = 0;
        void Count(ShipHit hit) => pulses++;
        fight.ShipStruck += Count;
        await CheckTools.WaitPhysicsFrames(this, BurnFrames);
        fight.ShipStruck -= Count;
        await Shoot(screen, isHot ? "star-heat" : "star-rim");
        var lost = before - fight.Current.Hull;
        var entries = fight.State!.Damage.Entries;
        var isNamed = entries is [{ } entry] && entry.Source == DamageSource.StarHeat && ScreenTexts.SourceName(entry.Source) == "Star, heat";
        var isHeard = _sounds?.IsPlaying(FightSounds.StarHeat) ?? false;
        var isRight = isHeard == isHot && (isHot ? pulses is >= 2 and <= 4 && lost > 0 && isNamed : pulses == 0 && lost == 0 && entries.Count == 0);
        return CheckTools.Report(isRight, $"A second {Math.Abs(depth):0} px {(isHot ? "inside" : "outside")} the rim: {pulses} pulses, {lost:0.0} hull points lost{(isNamed ? ", named" : string.Empty)}, the heat {(isHeard ? "roars" : "is silent")}.");
    }

    private async Task<bool> ShieldTakesAPulse(FightNode fight, Star star, SubViewport screen)
    {
        Place(fight, star, OffTheRim);
        var absorbed = 0.0;
        var lost = 0.0;
        void Count(ShipHit hit)
        {
            absorbed += hit.Absorbed;
            lost += hit.HullLost;
        }

        CheckTools.SetMouseHeld(MouseButton.Right, true);
        await CheckTools.WaitUntil(this, fight, BurnFrames, () => fight.Current.Shield.On);
        fight.ShipStruck += Count;
        await CheckTools.WaitPhysicsFrames(this, BurnFrames / 2);
        fight.ShipStruck -= Count;
        await Shoot(screen, "star-shield");
        CheckTools.SetMouseHeld(MouseButton.Right, false);
        return CheckTools.Report(absorbed > 0 && lost == 0, $"With the shield up in the heat: it took {absorbed:0.0}, the hull lost {lost:0.0}.");
    }

    private async Task<bool> BoatGetsOut(FightNode fight, Star star, ITarget boat, SubViewport screen)
    {
        if (boat is not Enemy enemy)
        {
            return CheckTools.Report(false, $"'{BoatFight}' brought no enemy.");
        }

        var spot = star.Shape.Center + new Vec2(0, -(star.HotZone.Radius - BoatDepth));
        fight.Place(new ShipState(spot + new Vec2(-200, -250), Vec2.Zero, 0));
        fight.Change(running => running with { Targets = [enemy with { Motion = new ShipState(spot, Vec2.Zero, Math.PI / 2) }] });
        var burns = 0;
        void Count(FightStep step) => burns += step.Burns.Count;
        fight.Stepped += Count;
        await CheckTools.WaitPhysicsFrames(this, BurnFrames / 2);
        await Shoot(screen, "star-boat");
        var isOut = await CheckTools.WaitUntil(this, fight, EscapeFrames, () => star.DamageAt(fight.State!.Targets[0].Position) == 0);
        fight.Stepped -= Count;
        var left = fight.State!.Targets.Single().Hull;
        return CheckTools.Report(isOut && burns > 0 && left < enemy.Kind.HullPoints && left > 0, $"A boat in the heat: {burns} pulse(s), {(isOut ? "got out" : "still in it")}, {left:0.0} of {enemy.Kind.HullPoints:0} hull points left.");
    }

    /// <summary>Puts the ship at rest left of the star, that far inside the rim, or outside it when negative.</summary>
    private static void Place(FightNode fight, Star star, double depth)
    {
        fight.Place(new ShipState(star.Shape.Center - new Vec2(star.HotZone.Radius - depth, 0), Vec2.Zero, 0));
    }

    private async Task Shoot(SubViewport screen, string name)
    {
        await CheckTools.WaitFrames(this, 1);
        CheckTools.SaveShot(screen, name);
    }
}
