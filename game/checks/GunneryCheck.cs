using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the weapon in the first slot (a cannon, a beam or a blast missile), run headless by scripts/build.ps1: in a fresh
/// arena the mouse is kept on a still practice drone in the weapon's range that the ship, at its start, has a clear
/// shot at. With the button up nothing fires; with the left button held the weapon hits the drone until it breaks
/// up. The drone is found in the arena data, so the check holds for any layout that has such a drone. Firing must
/// draw energy. Then the weapon keys: 1 and 2 select a slot, Alt+1 and Alt+2 add or remove one (the last one stays),
/// as the fight and the HUD show; with both slots active, holding the button fires both weapons. Exit code 0 on success.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class GunneryCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const int WarmupFrames = 10;

    private const int IdleFrames = 30;

    /// <summary>Upper limit for breaking the drone: 5 s of fire.</summary>
    private const int MaxFireFrames = 300;

    /// <summary>Frames of combined fire: long enough for both weapons to fire at least once.</summary>
    private const int CombinedFireFrames = 30;

    /// <summary>Each key press and the set it leaves (bit 0 slot 1, bit 1 slot 2), for a ship with two slots.</summary>
    private static readonly WeaponKeyStep[] KeySteps =
    [
        new(Key.Key2, false, 2),
        new(Key.Key1, true, 3),
        new(Key.Key2, true, 1),
        new(Key.Key1, true, 1),
        new(Key.Key2, false, 2),
        new(Key.Key3, false, 2),
        new(Key.Key1, false, 1),
        new(Key.Key2, true, 3),
    ];

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Gunnery check passed." : "Gunnery check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || fight is null)
        {
            GD.PushError($"{ArenaScenePath} did not load with a Fight node.");
            return false;
        }

        _screen!.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var arenaData = DataFiles.LoadArena().Value;
        if (fight.State is not { } state || arenaData is null || Target(state, arenaData) is not { } target)
        {
            Report(false, "The arena has a still drone in the first slot's range with a clear shot from the start (arena.json, weapons.json, ship.json).");
            return false;
        }

        var hud = arena.GetNodeOrNull<WeaponsHudView>("Hud/Weapons");
        return await StaysQuietWithoutTheButton(fight, target)
            && await BreaksTheDrone(fight, target)
            && await KeysChangeTheActiveSet(fight, hud)
            && await CombinedFireShootsBothWeapons(fight, target);
    }

    private async Task<bool> KeysChangeTheActiveSet(FightNode fight, WeaponsHudView? hud)
    {
        foreach (var step in KeySteps)
        {
            CheckTools.PressAndRelease(_screen!, step.Key, step.Alt);
            await CheckTools.WaitFrames(this, 2);
            var active = fight.State!.Armament.Active;
            var shown = hud?.ActiveShown;
            var passed = active.Mask == step.ExpectedMask && shown == active;
            var key = step.Alt ? $"Alt+{step.Key}" : step.Key.ToString();
            Report(passed, $"{key}: active set {active.Mask} (expected {step.ExpectedMask}), HUD shows {shown?.Mask.ToString() ?? "nothing"}.");
            if (!passed)
            {
                return false;
            }
        }

        return true;
    }

    private async Task<bool> CombinedFireShootsBothWeapons(FightNode fight, int target)
    {
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        var roundSeen = false;
        var missileSeen = false;
        for (var frame = 0; frame < CombinedFireFrames; frame++)
        {
            await AimAt(fight, target, 1);
            roundSeen |= fight.State!.Rounds.Count > 0;
            missileSeen |= fight.State.Missiles.Count > 0;
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var passed = roundSeen && missileSeen;
        Report(passed, $"Both slots active, button held: rounds {(roundSeen ? "seen" : "missing")}, missiles {(missileSeen ? "seen" : "missing")}.");
        return passed;
    }

    private async Task<bool> StaysQuietWithoutTheButton(FightNode fight, int target)
    {
        await AimAt(fight, target, IdleFrames);
        var state = fight.State!;
        var shots = state.Rounds.Count + state.Missiles.Count;
        var passed = shots == 0 && state.Drones[target].Condition == 1;
        Report(passed, $"Mouse on drone {target}, button up: no rounds or missiles ({shots}), drone whole ({state.Drones[target].Condition:0.00}).");
        return passed;
    }

    private async Task<bool> BreaksTheDrone(FightNode fight, int target)
    {
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        var frames = 0;
        var hitSeen = false;
        var lowestEnergy = fight.State!.Ship.Energy.Amount;
        while (frames < MaxFireFrames && !fight.State!.Drones[target].IsBroken)
        {
            await AimAt(fight, target, 1);
            hitSeen |= fight.State!.Drones[target].Condition < 1;
            lowestEnergy = System.Math.Min(lowestEnergy, fight.State.Ship.Energy.Amount);
            frames++;
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var state = fight.State!;
        // The bar may refill between cannon shots, so each shot shows as a dip rather than in the final amount.
        var passed = hitSeen && state.Drones[target].IsBroken && lowestEnergy < state.Ship.Energy.Capacity;
        Report(passed, $"Left button held on drone {target}: hit and broken after {frames} frames, energy as low as {lowestEnergy:0.0}.");
        return passed;
    }

    /// <summary>Keeps the mouse on the drone's spot on screen (the camera leads toward the mouse, so the spot moves).</summary>
    private async Task AimAt(FightNode fight, int target, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            var world = fight.State!.Drones[target].Position.ToGodot();
            _screen!.PushInput(new InputEventMouseMotion { Position = _screen.GetCanvasTransform() * world });
            await CheckTools.WaitPhysicsFrames(this, 1);
        }
    }

    /// <summary>The first still drone within the first slot's range with no asteroid or other drone between it and the ship.</summary>
    private static int? Target(Fight fight, ArenaLayout arena)
    {
        var start = fight.Ship.Motion.Position;
        var weapon = fight.Armament.Slots[0].Weapon;
        var range = weapon.Cannon?.Range ?? weapon.Beam?.Range ?? weapon.Missile?.Range ?? 0;
        for (var index = 0; index < fight.Drones.Count; index++)
        {
            var drone = fight.Drones[index];
            var line = new Segment(start, drone.Position);
            var others = fight.Drones.Where((_, other) => other != index).Select(other => other.Shape);
            var blocked = arena.Asteroids.Select(asteroid => asteroid.Shape).Concat(others).Any(shape => line.EntersAt(shape) is not null);
            if (drone.Placement.Patrol is null && (drone.Position - start).Length < range && !blocked)
            {
                return index;
            }
        }

        return null;
    }

    private static void Report(bool passed, string text)
    {
        if (passed)
        {
            GD.Print($"Pass. {text}");
        }
        else
        {
            GD.PushError($"FAIL. {text}");
        }
    }
}
