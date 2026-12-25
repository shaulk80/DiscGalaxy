using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the Choir minelayer's fight (decision 0056), run headless by scripts/build.ps1: the arena is set up with
/// that fight of fights.json, as the loadout screen's fight list does, and the ship waits at its start. The minelayer
/// must wind up and lay a string of mines; they must creep to the still ship and take hull from it; its wind-up, the
/// laying, the blasts and the hits must ask for their sounds. Then one mine is put in the line of fire and must be shot
/// by the autocannon without harm to the ship, and one
/// laid right beside the ship must go off at once. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class MinelayerCheck : Node
{
    private const string MinelayerFight = "choir-minelayer";

    /// <summary>Upper limit for the minelayer to come in and its mines to creep to the ship: 25 s.</summary>
    private const int MaxFrames = 1500;

    /// <summary>How long the mouse is kept on the mine with the button held: 1 s.</summary>
    private const int AimFrames = 60;

    /// <summary>Pixels from the ship to the mine put in its line of fire: outside its trigger radius.</summary>
    private const double MineGap = 250;

    /// <summary>Frames between two screenshots, taken only when a folder for them is given.</summary>
    private const int ShotEvery = 60;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Minelayer check passed." : "Minelayer check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var check = await HullCheckFight.Start(this, _screen!, CheckTools.BalancedHull, fightId: MinelayerFight);
        if (check?.Fight.State?.Targets is not [Enemy { Kind.Layer: { WindUpSound: { } windUp, Sound: { } sound } layer }])
        {
            return CheckTools.Report(false, $"The {MinelayerFight} fight must hold one enemy with a mine layer that names its sounds.");
        }

        return await ItsMinesCreepToTheStillShip(check.Fight, layer)
            && check.Sounds.Report("its wind-up, mines and blasts", windUp, sound, FightSounds.Blast, FightSounds.ShipHullHit)
            && await ARoundShootsAMine(check.Fight, layer)
            && await AMineLaidBesideTheShipGoesOffAtOnce(check.Fight, layer);
    }

    private async Task<bool> ItsMinesCreepToTheStillShip(FightNode fight, LayerParameters layer)
    {
        var full = fight.Current.Hull;
        var glowSeen = false;
        var most = 0;
        var frames = 0;
        while (frames < MaxFrames && fight.Current.Hull == full)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            glowSeen |= fight.State!.Targets[0].WindUpFraction > 0;
            most = System.Math.Max(most, fight.State.HostileMines.Count);
            frames++;
            if (glowSeen && frames % ShotEvery == 0)
            {
                CheckTools.SaveShot(_screen!, $"minelayer-{frames}");
            }
        }

        var lost = full - fight.Current.Hull;
        var passed = glowSeen && most >= layer.Shots && most <= layer.Cap && lost == layer.Damage;
        return CheckTools.Report(passed, $"In {frames} frames: wind-up {(glowSeen ? "seen" : "missing")}, at most {most} mines out (cap {layer.Cap}), the first to reach the still ship took {lost} hull (expected {layer.Damage}).");
    }

    /// <summary>An armed mine lies in the turret's line of fire, with the left button held; the minelayer is on a long cooldown, so nothing else happens.</summary>
    private async Task<bool> ARoundShootsAMine(FightNode fight, LayerParameters layer)
    {
        var at = new Vec2(MineGap, 0);
        fight.Place(new ShipState(Vec2.Zero, Vec2.Zero, 0));
        fight.Change(state =>
        {
            var minelayer = (Enemy)state.Targets[0] with { Gun = new GunState(0, 60) };
            var mine = HostileMine.Laid(at, layer, minelayer.Source(ShipAttack.Mine)) with { Age = layer.ArmSeconds, Shooter = 0 };
            return state with { Targets = [minelayer], HostileMines = [mine] };
        });

        var before = fight.Current.Hull;
        var shot = 0;
        void Count(FightStep step) => shot += step.ShotDown.OfType<HostileMine>().Count();
        fight.Stepped += Count;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.AimAt(this, _screen!, () => at, AimFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        fight.Stepped -= Count;
        var passed = shot == 1 && fight.State!.HostileMines.Count == 0 && fight.Current.Hull == before;
        return CheckTools.Report(passed, $"The autocannon held on a mine: {shot} shot, {fight.State!.HostileMines.Count} left, ship hull {before:0} -> {fight.Current.Hull:0}.");
    }

    /// <summary>The minelayer lies beside the ship with the last mine of a string due.</summary>
    private async Task<bool> AMineLaidBesideTheShipGoesOffAtOnce(FightNode fight, LayerParameters layer)
    {
        fight.Change(state =>
        {
            var minelayer = (Enemy)state.Targets[0];
            var beside = new ShipState(state.Ship.Motion.Position + new Vec2(0, layer.TriggerRadius), Vec2.Zero, 0);
            return state with { Targets = [minelayer with { Motion = beside, Gun = new GunState(0, 0, 1, 0) }], HostileMines = [] };
        });

        var before = fight.Current.Hull;
        await CheckTools.WaitPhysicsFrames(this, 3);
        CheckTools.SaveShot(_screen!, "minelayer-beside");
        var lost = before - fight.Current.Hull;
        return CheckTools.Report(lost == layer.Damage && fight.State!.HostileMines.Count == 0, $"A mine laid beside the ship took {lost} hull at once (expected {layer.Damage}).");
    }
}
