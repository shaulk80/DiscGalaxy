using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of Reflect, the fast hull's signature system (decision 0035), run headless by scripts/build.ps1: the HUD
/// shows it ready; with the ship placed at rest halfway between the practice turret and the arena center, F goes down
/// as the turret's round comes close; Reflect runs on the HUD and takes its price, the round meets the reflecting
/// ring and flies back at the turret, which loses the round's damage times the reflect factor, and the ship's hull
/// stays whole; the start and the reflection ask for their sounds. Exit code 0 on success. Not exported
/// (export_presets.cfg excludes checks/).
/// </summary>
public partial class ReflectCheck : Node
{
    /// <summary>The id of the fast hull in game/data/hulls.json, the one with Reflect.</summary>
    private const string FastHull = "fast";

    private const string SignatureHudPath = "Hud/Signature";

    /// <summary>Seconds before the round would reach the ring at which F goes down, well inside the window.</summary>
    private const double LeadSeconds = 0.15;

    /// <summary>Physics frames to wait at most for the turret to fire (wind-up and cooldown, 2.5 s, with room).</summary>
    private const int MaxFireFrames = 300;

    /// <summary>Physics frames to wait at most for the reflected round to reach the turret (300 px at 750 px/s, with room).</summary>
    private const int MaxReturnFrames = 90;

    /// <summary>Energy the bar may regain in the frames between F and the look at it.</summary>
    private const double PriceTolerance = 3;

    /// <summary>Frames to wait for the HUD to show a change in the fight.</summary>
    private const int HudFrames = 2;

    private readonly List<RoundReflected> _reflections = [];

    private readonly List<ShotHit> _hits = [];

    public override async void _Ready()
    {
        var passed = await RunSteps(CheckTools.AddGameViewport(this));
        CheckTools.SetHeld(Key.F, false);
        GD.Print(passed ? "Reflect check passed." : "Reflect check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var check = await HullCheckFight.Start(this, screen, FastHull);
        var hud = check?.Fight.GetParent()?.GetNodeOrNull<SignatureHudView>(SignatureHudPath);
        if (check?.Hull.Signature is not { Reflect: { } reflect } signature || hud is null)
        {
            return CheckTools.Report(false, $"The fast hull has no Reflect in its data, or the arena has no {SignatureHudPath}.");
        }

        var fight = check.Fight;
        var ready = CheckTools.Report(hud.Visible && hud.PhaseShown == SignaturePhase.Ready, $"The HUD shows {signature.Name} ready ({hud.PhaseShown}, visible {hud.Visible}).");
        if (PlaceInTurretRange(fight, check.Hull) is not { } turret)
        {
            return false;
        }

        fight.Stepped += step =>
        {
            _reflections.AddRange(step.Reflections);
            _hits.AddRange(step.Hits.Where(hit => hit.TargetIndex == turret));
        };
        var before = fight.State!.Targets[turret].Hull;
        if (!await WaitForIncomingRound(fight, check.Hull.Shield.Radius))
        {
            return CheckTools.Report(false, "The turret fires a round at the ship.");
        }

        var energy = fight.Current.Energy.Amount;
        await PressF();
        var started = Started(fight, hud, signature, energy);
        var returned = await Returned(fight, reflect, turret, before);
        var sounds = check.Sounds.Report(signature.Name, FightSounds.Reflect, FightSounds.ReflectHit);
        return ready & started & returned & sounds;
    }

    /// <summary>Puts the ship at rest halfway from the turret toward the arena center; its index, or null, reported, without one.</summary>
    private static int? PlaceInTurretRange(FightNode fight, ShipParameters hull)
    {
        var targets = fight.State!.Targets;
        var turret = targets.ToList().FindIndex(target => target is Drone { Placement.Gun: not null });
        var arena = DataFiles.LoadArena().Value;
        if (turret < 0 || arena is null || ((Drone)targets[turret]).Placement.Gun is not { } gun)
        {
            CheckTools.Report(false, "The training fight has a turret (a drone with a 'gun' in asteroid-field.json).");
            return null;
        }

        var position = targets[turret].Position;
        var spot = new ShipState(position + (position * (-gun.Range / 2 / position.Length)), Vec2.Zero, 0);
        if (!ArenaCollisions.IsClear(spot, hull.HullShape, arena))
        {
            CheckTools.Report(false, $"The spot halfway from the turret to the center, {spot.Position}, is clear of asteroids and the wall.");
            return null;
        }

        fight.Place(spot);
        return turret;
    }

    /// <summary>Waits until a hostile round is <see cref="LeadSeconds"/> from the shield's ring; false when none comes.</summary>
    private async Task<bool> WaitForIncomingRound(FightNode fight, double ringRadius)
    {
        for (var frame = 0; frame < MaxFireFrames; frame++)
        {
            var ship = fight.Current.Motion.Position;
            if (fight.State!.HostileRounds.Any(round => (round.Position - ship).Length - ringRadius <= round.Velocity.Length * LeadSeconds))
            {
                return true;
            }

            await CheckTools.WaitPhysicsFrames(this, 1);
        }

        return false;
    }

    /// <summary>Holds F for one physics frame and lets it go, then lets the HUD show the result.</summary>
    private async Task PressF()
    {
        CheckTools.SetHeld(Key.F, true);
        await CheckTools.WaitPhysicsFrames(this, 1);
        CheckTools.SetHeld(Key.F, false);
        await CheckTools.WaitFrames(this, HudFrames);
    }

    /// <summary>Reports whether Reflect runs, or ran and already met the round, shown on the HUD, and took its price.</summary>
    private bool Started(FightNode fight, SignatureHudView hud, SignatureParameters signature, double energy)
    {
        var ship = fight.Current;
        var paid = ship.Energy.Amount <= energy - signature.Energy + PriceTolerance;
        var runs = ship.Signature.IsRunning && hud.PhaseShown == SignaturePhase.Running;
        return CheckTools.Report(paid && runs, $"F starts {signature.Name}: {ship.Signature.Phase}, {hud.PhaseShown} on the HUD, the bar at {ship.Energy.Amount:0.#} from {energy:0.#}.");
    }

    /// <summary>Waits for the reflected round to reach the turret; reports its damage there and that the ship took none.</summary>
    private async Task<bool> Returned(FightNode fight, ReflectParameters reflect, int turret, double before)
    {
        for (var frame = 0; frame < MaxReturnFrames && _hits.Count == 0; frame++)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
        }

        var state = fight.State!;
        var damage = _reflections.Sum(reflection => reflection.Damage);
        var expected = System.Math.Max(0, before - damage);
        var reflected = _reflections.Count == 1 && _reflections[0].Shooter == turret;
        var hull = state.Targets[turret].Hull;
        var passed = reflected && _hits.Count == 1 && System.Math.Abs(hull - expected) < 0.001 && damage > 0 && state.Ship.Hull == fight.HullPoints && state.Damage.ByTotal.Count == 0;
        return CheckTools.Report(passed, $"The round flies back: {_reflections.Count} reflected at {damage:0.#} (factor {reflect.DamageFactor}), {_hits.Count} hits on the turret, its hull {before:0.#} to {hull:0.#} (expected {expected:0.#}), the ship's hull {state.Ship.Hull:0.#} of {fight.HullPoints:0.#}.");
    }
}
