using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the Brakk mortar fight, run headless by scripts/build.ps1: the arena is set up with that fight of
/// fights.json, as the loadout screen's fight list does, and the ship waits at its start. The fight must hold one enemy
/// with a mortar, its muzzle in the middle of the mouth its sprite shows; it must wind up and mark several spots, and its bursts must take hull from the still ship. Its
/// wind-up, its shells, their bursts and the hits must ask for their sounds. Then the ship is put beside it, where
/// it goes on shelling the ship and hurts only the ship. Exit code 0 on success. Not exported (export_presets.cfg
/// excludes checks/).
/// </summary>
public partial class MortarCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string MortarFight = "brakk-mortar";

    private const int WarmupFrames = 10;

    /// <summary>Pixels the muzzle in the data may lie off the middle of the mouth in the sprite.</summary>
    private const float MuzzleTolerance = 0.6f;

    /// <summary>Upper limit for the mortar to come in, wind up and hit the ship: 20 s.</summary>
    private const int MaxSalvoFrames = 1200;

    /// <summary>Spots marked at the same time that count as several.</summary>
    private const int SeveralSpots = 2;

    /// <summary>How long the ship stays beside the mortar: 5 s, longer than its cooldown.</summary>
    private const int CloseFrames = 300;

    /// <summary>Pixels from the mortar at which the ship is kept beside it, so near that the blasts reach the mortar too.</summary>
    private const double CloseDistance = 200;

    /// <summary>Frames between two screenshots of the salvo, taken only when a folder for them is given.</summary>
    private const int ShotEvery = 20;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Mortar check passed." : "Mortar check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || fight is null)
        {
            GD.PushError($"{ArenaScenePath} did not load as an arena screen with a Fight node.");
            return false;
        }

        arena.Setup(null, MortarFight);
        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var targets = fight.State?.Targets ?? [];
        var shelling = targets.Count == 1 && targets[0] is Enemy { Kind.Mortar: not null };
        if (!CheckTools.Report(shelling, $"The {MortarFight} fight holds {targets.Count} target(s); it must be one enemy with a mortar."))
        {
            return false;
        }

        var sounds = new SoundsAsked(fight);
        return ItsMuzzleIsInTheMouthOfItsSprite(Mortar(fight).Kind)
            && await ItMarksSpotsAndHitsTheShip(fight)
            && sounds.Report("its wind-up, shells and bursts", Mortar(fight).Kind.Mortar!.WindUpSound!, Mortar(fight).Kind.Mortar!.Sound!, FightSounds.Blast, FightSounds.ShipHullHit)
            && await AShipBesideItIsShelledToo(fight);
    }

    private static Enemy Mortar(FightNode fight)
    {
        return (Enemy)fight.State!.Targets[0];
    }

    /// <summary>The wind-up glows at the muzzle, so it fills the mouth only when the two lie at the same place.</summary>
    private static bool ItsMuzzleIsInTheMouthOfItsSprite(EnemyKind kind)
    {
        var muzzle = (kind.Mortar!.Muzzle?.Point ?? Vec2.Zero).ToGodot();
        var mouth = SpriteMouth.Center(kind.Id, kind.HullShape);
        var passed = mouth is { } center && center.DistanceTo(muzzle) <= MuzzleTolerance;
        return CheckTools.Report(passed, $"The muzzle in the data lies at {muzzle}, the middle of the sprite's mouth at {mouth?.ToString() ?? "no dark spot"}.");
    }

    private async Task<bool> ItMarksSpotsAndHitsTheShip(FightNode fight)
    {
        var full = fight.Current.Hull;
        var glowSeen = false;
        var marked = 0;
        var frames = 0;
        while (frames < MaxSalvoFrames && fight.Current.Hull == full)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            glowSeen |= Mortar(fight).WindUpFraction > 0;
            marked = System.Math.Max(marked, fight.State!.HostileShells.Count);
            frames++;
            if (fight.State.HostileShells.Count > 0 && frames % ShotEvery == 0)
            {
                CheckTools.SaveShot(_screen!, $"mortar-{frames}");
            }
        }

        var passed = glowSeen && marked >= SeveralSpots && fight.Current.Hull < full;
        return CheckTools.Report(passed, $"In {frames} frames: wind-up {(glowSeen ? "seen" : "missing")}, {marked} spots marked at once, ship hull {fight.Current.Hull:0}/{full:0}.");
    }

    private async Task<bool> AShipBesideItIsShelledToo(FightNode fight)
    {
        fight.Change(state => state with { HostileShells = [] });
        var before = fight.Current.Hull;
        var mortarBefore = Mortar(fight).Hull;
        for (var frame = 0; frame < CloseFrames; frame++)
        {
            KeepBeside(fight);
            if (frame % ShotEvery == 0)
            {
                CheckTools.SaveShot(_screen!, $"mortar-beside-{frame}-glow-{Mortar(fight).WindUpFraction * 100:0}");
            }

            await CheckTools.WaitPhysicsFrames(this, 1);
        }

        var mortarAfter = Mortar(fight).Hull;
        var passed = fight.Current.Hull < before && mortarAfter == mortarBefore;
        return CheckTools.Report(passed, $"Beside the mortar for {CloseFrames} frames: ship hull {before:0} -> {fight.Current.Hull:0}, it must lose some; mortar hull {mortarBefore:0} -> {mortarAfter:0}, it must lose none.");
    }

    /// <summary>Keeps the ship close to the mortar, on the side of the arena's center, at the mortar's own speed.</summary>
    private static void KeepBeside(FightNode fight)
    {
        var mortar = Mortar(fight);
        var inward = mortar.Position * (-1 / mortar.Position.Length);
        fight.Place(new ShipState(mortar.Position + (inward * CloseDistance), mortar.Velocity, 0));
    }
}
