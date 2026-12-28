using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the pickups, run headless by scripts/build.ps1: in the training fight, with the hull and the bar low,
/// the ship is put on the first repair pickup of asteroid-field.json, then on the first energy pickup. Each one is taken: the
/// hull or the bar fills by the pickup's amount, its HUD bar flashes, its sound is asked for and the pickup is away.
/// Moved off, with the wait of the taken repair pickup cut short, it comes back. With "-- --shots=&lt;folder&gt;" it saves
/// the screen as a pickup is taken, beside one on its way back and beside a ready one of each kind. Exit code 0 on success. Not exported (export_presets.cfg
/// excludes checks/).
/// </summary>
public partial class PickupCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    private const int WarmupFrames = 10;

    private const int TakeFrames = 3;

    private const int ReturnFrames = 20;

    private const double LowHull = 40;

    /// <summary>Pixels west of a pickup the ship waits for a screenshot.</summary>
    private const double ShotDistance = 160;

    /// <summary>Frames for the camera to settle before a screenshot.</summary>
    private const int ShotFrames = 30;

    private const double LowEnergy = 10;

    /// <summary>Longer than a HUD bar's flash, so the bar the last pickup flashed has calmed down.</summary>
    private const int SettleFrames = 30;

    public override async void _Ready()
    {
        var screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps(screen);
        GD.Print(passed ? "Pickup check passed." : "Pickup check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        var hullBar = arena?.GetNodeOrNull<HudBarView>("Hud/Hull");
        var energyBar = arena?.GetNodeOrNull<HudBarView>("Hud/Energy");
        var rules = DataFiles.LoadArena().Value?.Pickups;
        if (arena is null || fight is null || hullBar is null || energyBar is null || rules is null)
        {
            GD.PushError($"{ArenaScenePath} did not load with a Fight node and the HUD bars, or asteroid-field.json has no pickups.");
            return false;
        }

        arena.Setup(null, TrainingFight);
        screen.AddChild(arena);
        var sounds = new SoundsAsked(fight);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        fight.Change(state => state with { Ship = state.Ship with { Hull = LowHull, Energy = state.Ship.Energy with { Amount = LowEnergy } } });
        var repair = await Takes(fight, PickupKind.Repair, rules.Repair.Amount, hullBar, energyBar);
        var energy = await Takes(fight, PickupKind.Energy, rules.Energy.Amount, energyBar, hullBar);
        var sounded = sounds.Report("the pickups taken", FightSounds.RepairPickup, FightSounds.EnergyPickup);
        CheckTools.SaveShot(screen, "pickup-taken");
        await ShootBeside(fight, screen, IndexOf(fight, PickupKind.Energy, ready: false), "pickup-away");
        await ShootBeside(fight, screen, IndexOf(fight, PickupKind.Energy, ready: true), "pickup-energy");
        await ShootBeside(fight, screen, IndexOf(fight, PickupKind.Repair, ready: true), "pickup-repair");
        var back = await ComesBack(fight, PickupKind.Repair);
        return repair & energy & sounded & back;
    }

    /// <summary>Puts the ship at rest on the first pickup of the kind and checks that it takes it.</summary>
    /// <param name="filled">The HUD bar the pickup fills, which must flash.</param>
    /// <param name="other">The other HUD bar, which must not.</param>
    private async Task<bool> Takes(FightNode fight, PickupKind kind, double amount, HudBarView filled, HudBarView other)
    {
        var index = IndexOf(fight, kind);
        if (index < 0)
        {
            return CheckTools.Report(false, $"asteroid-field.json has a {kind} pickup.");
        }

        await CheckTools.WaitPhysicsFrames(this, SettleFrames);
        var before = Level(fight.Current, kind);
        fight.Place(new ShipState(fight.State!.Pickups[index].Shape.Center, Vec2.Zero, 0));
        await CheckTools.WaitPhysicsFrames(this, TakeFrames);
        var gained = Level(fight.Current, kind) - before;

        // Over the frames the bar also recharges a little; the hull does not repair by itself.
        var filledBy = gained >= amount - 1e-6 && gained < amount + 1;
        var away = !fight.State!.Pickups[index].IsReady;
        var flashed = filled.Flashing && !other.Flashing;
        return CheckTools.Report(
            filledBy && away && flashed,
            $"{kind} pickup {index}: {before:0.0} to {Level(fight.Current, kind):0.0} (amount {amount:0}), {(away ? "away" : "still ready")}, its bar {(filled.Flashing ? "flashes" : "does not flash")}, the other {(other.Flashing ? "flashes" : "does not flash")}.");
    }

    /// <summary>Moves the ship off, cuts the taken pickup's wait short and checks that it is ready again.</summary>
    private async Task<bool> ComesBack(FightNode fight, PickupKind kind)
    {
        var index = IndexOf(fight, kind);
        fight.Place(new ShipState(Vec2.Zero, Vec2.Zero, 0));
        fight.Change(state => state with { Pickups = [.. state.Pickups.Select((pickup, at) => at == index ? pickup with { Wait = 0.1 } : pickup)] });
        await CheckTools.WaitPhysicsFrames(this, ReturnFrames);
        var ready = index >= 0 && fight.State!.Pickups[index].IsReady;
        return CheckTools.Report(ready, $"{kind} pickup {index} is {(ready ? "back" : "still away")} once its wait ran out.");
    }

    /// <summary>Puts the ship at rest a little west of the pickup, so both are on the screen, and saves the screen.</summary>
    private async Task ShootBeside(FightNode fight, SubViewport screen, int index, string name)
    {
        if (index < 0)
        {
            return;
        }

        fight.Place(new ShipState(fight.State!.Pickups[index].Shape.Center + new Vec2(-ShotDistance, 0), Vec2.Zero, 0));
        await CheckTools.WaitFrames(this, ShotFrames);
        CheckTools.SaveShot(screen, name);
    }

    /// <summary>The first pickup of the kind, or the first that is (or is not) ready when <paramref name="ready"/> is given; -1 for none.</summary>
    private static int IndexOf(FightNode fight, PickupKind kind, bool? ready = null)
    {
        var pickups = fight.State?.Pickups ?? [];
        for (var index = 0; index < pickups.Count; index++)
        {
            if (pickups[index].Kind == kind && (ready is null || pickups[index].IsReady == ready))
            {
                return index;
            }
        }

        return -1;
    }

    private static double Level(Ship ship, PickupKind kind)
    {
        return kind == PickupKind.Repair ? ship.Hull : ship.Energy.Amount;
    }
}
