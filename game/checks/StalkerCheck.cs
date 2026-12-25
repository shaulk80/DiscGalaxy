using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the Skarn stalker's fight (decision 0059), run headless by scripts/build.ps1: the arena is set up with that
/// fight of fights.json, as the loadout screen's fight list does, and the ship waits at its start. The stalker must come in,
/// cloak, show itself before its burst, and hit the still ship; its cloak coming on and going off and the hit must ask for
/// their sounds. Then it is put cloaked beside the ship: the tactical pause must not mark it, and marks it again once it is
/// uncloaked; a round of the ship must break its cloak, and it must attack all the same. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class StalkerCheck : Node
{
    private const string StalkerFight = "skarn-stalker";

    /// <summary>Upper limit for the stalker to come in, cloak and strike: 15 s.</summary>
    private const int MaxFrames = 900;

    /// <summary>A round's flight from halfway to the stalker: 0.5 s.</summary>
    private const int RoundFrames = 30;

    /// <summary>Upper limit for the stalker to turn to the ship and wind up once its cloak is broken: 1.5 s.</summary>
    private const int AttackFrames = 90;

    /// <summary>Pixels from the ship to the stalker put in its place, farther than it strikes from out of its cloak.</summary>
    private const double Gap = 400;

    /// <summary>Frames between two screenshots, taken only when a folder for them is given.</summary>
    private const int ShotEvery = 10;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        // The check runs on while the tree is paused, as the arena root does.
        ProcessMode = ProcessModeEnum.Always;
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Stalker check passed." : "Stalker check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var check = await HullCheckFight.Start(this, _screen!, CheckTools.BalancedHull, fightId: StalkerFight);
        if (check?.Fight.State?.Targets is not [Enemy { Kind: { Cloak: { Sound: { } sound, OffSound: { } offSound } cloak, Gun: { } gun } }])
        {
            return CheckTools.Report(false, $"The {StalkerFight} fight must hold one enemy with a gun and a cloak that names its sounds.");
        }

        return await ItStrikesOutOfItsCloak(check.Fight, gun)
            && check.Sounds.Report("its cloak and its hits", sound, offSound, FightSounds.ShipHullHit)
            && await ThePauseMarksItOnlyInPlainSight(check.Fight, cloak)
            && await ARoundBreaksItsCloak(check.Fight, cloak);
    }

    private async Task<bool> ItStrikesOutOfItsCloak(FightNode fight, GunParameters gun)
    {
        var full = fight.Current.Hull;
        var cloaked = false;
        var warned = false;
        var hidden = false;
        var frames = 0;
        while (frames < MaxFrames && fight.Current.Hull == full)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            var stalker = fight.State!.Targets[0];
            cloaked |= stalker.IsCloaked;
            warned |= cloaked && stalker.WindUpFraction > 0;
            hidden |= stalker.IsCloaked && stalker.WindUpFraction > 0;
            frames++;
            if (cloaked && frames % ShotEvery == 0)
            {
                CheckTools.SaveShot(_screen!, $"stalker-{frames}");
            }
        }

        var lost = full - fight.Current.Hull;
        var passed = cloaked && warned && !hidden && lost >= gun.Damage;
        return CheckTools.Report(passed, $"In {frames} frames: {(cloaked ? "cloaked" : "never cloaked")}, warned {(warned ? "in" : "not in")} plain sight{(hidden ? " and in its cloak" : "")}, {lost} hull lost.");
    }

    private async Task<bool> ThePauseMarksItOnlyInPlainSight(FightNode fight, CloakParameters cloak)
    {
        var overlay = _screen!.GetChild(0).GetNode<PauseOverlay>("Hud/Pause");
        var cloaks = _screen.GetChild(0).GetNode<CloakLayer>("Cloaks");
        Places(fight, new CloakState(cloak.Seconds / 2));
        await PressPause();
        var whileCloaked = overlay.Marked.Count;
        var hazes = cloaks.Drawn;
        var shown = overlay.Visible;
        CheckTools.SaveShot(_screen, "stalker-pause-cloaked");
        await PressPause();
        Places(fight, new CloakState(0, cloak.Recover));
        await PressPause();
        var inSight = overlay.Marked.Count;
        var hazesInSight = cloaks.Drawn;
        CheckTools.SaveShot(_screen, "stalker-pause");
        await PressPause();
        return CheckTools.Report(hazes == 1 && hazesInSight == 0, $"Hazes drawn: {hazes} while it is cloaked (expected 1), {hazesInSight} in plain sight (expected 0).")
            & CheckTools.Report(shown && whileCloaked == 0 && inSight == 1, $"The pause marks {whileCloaked} targets while the stalker is cloaked (expected 0) and {inSight} in plain sight (expected 1).");
    }

    private async Task<bool> ARoundBreaksItsCloak(FightNode fight, CloakParameters cloak)
    {
        const double Damage = 5;
        Places(fight, new CloakState(cloak.Seconds / 2));
        var before = fight.State!.Targets[0].Hull;
        fight.Change(state => state with { Rounds = [new Round(new Vec2(Gap / 2, 0), new Vec2(1100, 0), 1, Damage)] });
        await CheckTools.WaitPhysicsFrames(this, RoundFrames);
        var stalker = (Enemy)fight.State!.Targets[0];
        var broken = !stalker.IsCloaked && stalker.Hull == before - Damage;
        var attacks = await CheckTools.WaitUntil(this, fight, AttackFrames, () => fight.State!.Targets[0].WindUpFraction > 0);
        return CheckTools.Report(broken && attacks, $"A round of {Damage} at the shimmer: the cloak is {(stalker.IsCloaked ? "still on" : "broken")}, stalker hull {before:0} -> {stalker.Hull:0}, and it {(attacks ? "attacks" : "does not attack")} from where it is.");
    }

    private async Task PressPause()
    {
        CheckTools.PressAndRelease(_screen!, Key.Space);
        await CheckTools.WaitFrames(this, 3);
    }

    /// <summary>Puts the ship at rest in the middle with its nose along +X, and the stalker at rest ahead of it, its cloak as given and nothing in flight.</summary>
    private static void Places(FightNode fight, CloakState cloak)
    {
        fight.Place(new ShipState(Vec2.Zero, Vec2.Zero, 0));
        fight.Change(state =>
        {
            var stalker = (Enemy)state.Targets[0];
            var placed = new ShipState(new Vec2(Gap, 0), Vec2.Zero, System.Math.PI / 2);
            return state with { Targets = [stalker with { Motion = placed, Gun = default, Cloak = cloak }], HostileRounds = [] };
        });
    }
}
