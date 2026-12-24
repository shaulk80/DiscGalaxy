using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the Choir cantors' fight (decision 0057), run headless by scripts/build.ps1: the arena is set up with that
/// fight of fights.json, as the loadout screen's fight list does, and the ship waits at its start. The pair must take the
/// ship between them, warn with their line for as long as their data says and only then burn it, with the sounds of the warning, the beam and the
/// hits. Then the pair is put on two sides of an asteroid with the ship beside it: the beam must stay out and take nothing.
/// Last, one of them is broken: the beam must be gone and the other must fire its gun. Exit code 0 on success. Not
/// exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class CantorCheck : Node
{
    private const string CantorFight = "choir-cantors";

    /// <summary>Upper limit for the pair to come in, warn and burn: 15 s.</summary>
    private const int MaxBeamFrames = 900;

    /// <summary>How long the beam is left on the ship, and on the asteroid: 1 s.</summary>
    private const int BurnFrames = 60;

    /// <summary>Upper limit for the last one to fire: 10 s.</summary>
    private const int MaxGunFrames = 600;

    /// <summary>Pixels from the asteroid's edge to the ship and to each of the pair.</summary>
    private const double RockGap = 80;

    private SubViewport? _screen;

    /// <summary>The last step of the fight.</summary>
    private FightStep? _step;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Cantor check passed." : "Cantor check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var check = await HullCheckFight.Start(this, _screen!, CheckTools.BalancedHull, fightId: CantorFight);
        var part = (check?.Fight.State?.Targets.FirstOrDefault() as Enemy?)?.Kind.Phases.Select(phase => phase.Crossbeam).FirstOrDefault(beam => beam is not null);
        if (check is null || part?.WindUpSound is not { } warningSound || check.Fight.State!.Targets.Count != 2)
        {
            return CheckTools.Report(false, $"The {CantorFight} fight must hold two enemies with a beam between them and a sound for its warning.");
        }

        check.Fight.Stepped += step => _step = step;
        return await TheBeamWarnsThenBurns(check.Fight, part)
            && check.Sounds.Report("the warning, the beam and the hits", warningSound, part.Sound, FightSounds.ShipHullHit)
            && await ARockPutsTheBeamOut(check.Fight, part)
            && await TheLastOneFiresItsGun(check.Fight);
    }

    private async Task<bool> TheBeamWarnsThenBurns(FightNode fight, CrossbeamPart part)
    {
        var full = fight.Current.Hull;
        var warned = 0;
        var frames = 0;
        while (frames < MaxBeamFrames && fight.Current.Hull == full)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            frames++;
            var isWarning = _step?.Crossbeams.Any(beam => beam.Warning < 1) ?? false;
            warned += isWarning ? 1 : 0;
            if (warned == BurnFrames / 2 && isWarning)
            {
                CheckTools.SaveShot(_screen!, "cantor-warning");
            }
        }

        await CheckTools.WaitPhysicsFrames(this, BurnFrames);
        CheckTools.SaveShot(_screen!, "cantor-burn");
        var lost = full - fight.Current.Hull;
        var expected = part.DamagePerSecond * BurnFrames / Engine.PhysicsTicksPerSecond;
        var passed = warned >= (part.WarnSeconds * Engine.PhysicsTicksPerSecond) - 2 && Mathf.Abs(lost - expected) <= part.DamagePerSecond * 0.1;
        return CheckTools.Report(passed, $"In {frames} frames: {warned} frames of warning (expected {part.WarnSeconds} s), then {lost:0.0} hull lost in {BurnFrames} frames (expected about {expected:0.0}).");
    }

    /// <summary>The pair at the start of its burn, with the largest asteroid between them and the ship beside it on their line.</summary>
    private async Task<bool> ARockPutsTheBeamOut(FightNode fight, CrossbeamPart part)
    {
        var rock = DataFiles.LoadArena().Value!.Asteroids.MaxBy(asteroid => asteroid.Radius)!;
        var center = rock.Shape.Center;
        var beside = new Vec2(rock.Radius + RockGap, 0);
        fight.Place(new ShipState(center + beside, Vec2.Zero, 0));
        fight.Change(state => state with { Targets = [Burning(state, 0, center + (beside * 2), part), Burning(state, 1, center - beside, part)] });
        var before = fight.Current.Hull;
        var covered = 0;
        for (var frame = 0; frame < BurnFrames; frame++)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            covered += _step!.Crossbeams.Any(beam => beam is { Warning: >= 1, Cover: not null }) ? 1 : 0;
            if (frame == BurnFrames / 2)
            {
                CheckTools.SaveShot(_screen!, "cantor-rock");
            }
        }

        var passed = covered >= BurnFrames - 1 && fight.Current.Hull == before;
        return CheckTools.Report(passed, $"With a rock between them for {covered} of {BurnFrames} frames the ship lost {before - fight.Current.Hull:0.0} hull.");
    }

    /// <summary>The enemy at the place at rest, in its beam's phase with the warning just over.</summary>
    private static Enemy Burning(Fight state, int index, Vec2 place, CrossbeamPart part)
    {
        var enemy = (Enemy)state.Targets[index];
        var phase = enemy.Kind.Phases.ToList().FindIndex(entry => entry.Crossbeam is not null);
        return enemy with { Motion = new ShipState(place, Vec2.Zero, 0), Phase = new PhaseState(phase, part.WarnSeconds, Partner: 1 - index) };
    }

    private async Task<bool> TheLastOneFiresItsGun(FightNode fight)
    {
        fight.Change(state => state with { Targets = [state.Targets[0].Damaged(state.Targets[0].FullHull), state.Targets[1]] });
        var shots = 0;
        var beams = 0;
        var frames = 0;
        while (frames < MaxGunFrames && shots == 0)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            frames++;
            beams += _step!.Crossbeams.Count;
            shots += _step.Fired.Count(shot => shot.IsHostile);
        }

        CheckTools.SaveShot(_screen!, "cantor-alone");
        return CheckTools.Report(shots > 0 && beams == 0, $"After one broke: {beams} beams, and the other fired after {frames} frames.");
    }
}
