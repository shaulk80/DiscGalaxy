using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Runs the fight: the weapon keys (<see cref="WeaponKeys"/>) change the set of firing slots when pressed; each
/// physics step it reads the flight keys and the shield button (<see cref="ShipControls"/>), the left mouse button and the
/// mouse aim, steps the Core <see cref="Fight"/> (ship, weapons, drones and enemies, rounds, missiles), and hands the result
/// to the ship and the combat view to draw. It stays still until <see cref="Begin"/> gives it its data, once the
/// fight has an outcome, during the tactical pause (Space starts and ends it, Esc ends it), when only the weapon
/// keys work, and while the arena holds it (<see cref="Hold"/>) to ask whether to give up. The ship is not drawn once it
/// left through the exit portal.
/// </summary>
public partial class FightNode : Node
{
    /// <summary>The tactical pause key of the brief; physical, like the other keys.</summary>
    private const Key PauseKey = Key.Space;

    private FightData? _data;

    private Fight? _fight;

    private ShipInput _input = ShipInput.None;

    private DriftKey _drift = DriftKey.Released;

    private ShipNode? _ship;

    private CombatView? _combat;

    private ShipCamera? _camera;

    /// <summary>True while the arena holds the fight (<see cref="Hold"/>).</summary>
    private bool _held;

    /// <summary>Raised for every hostile round or strike that hit the player's ship, for the HUD bar it took points from.</summary>
    public event Action<ShipHit>? ShipStruck;

    /// <summary>Raised after each physics step of the fight, with what the step did; for the sounds.</summary>
    public event Action<FightStep>? Stepped;

    /// <summary>The fight after the last physics step, or null before it began; read by the gunnery check.</summary>
    public Fight? State => _fight;

    /// <summary>Motion, energy and afterburner after the last physics step; read by the HUD and the flight check.</summary>
    public Ship Current => _fight?.Ship ?? default;

    /// <summary>True while the ship drifts, so flight assist is off.</summary>
    public bool Drifting => _input.Drift;

    /// <summary>A press of the drift key starts or ends the drift instead of holding it; set by the arena screen from the player's settings.</summary>
    public bool DriftToggles { get; set; }

    /// <summary>The speed limit from the ship data, or null before the fight began.</summary>
    public double? MaxSpeed => _data?.Ship.MaxSpeed;

    /// <summary>What combined fire multiplies the energy by now (1 while Overcharge runs), or null before the fight began; for the HUD.</summary>
    public double? CombinedFireFactor => _data is null || _fight is null ? null : _fight.Ship.CombinedFireFactor(_data.Ship);

    /// <summary>The hull's signature system from the ship data, or null for a hull without one or before the fight began; for the HUD.</summary>
    public SignatureParameters? Signature => _data?.Ship.Signature;

    /// <summary>The hull's shield from the ship data, or null before the fight began; for the HUD.</summary>
    public ShieldParameters? Shield => _data?.Ship.Shield;

    /// <summary>The ship's hull points at the start, from the ship data, or null before the fight began; for the HUD.</summary>
    public double? HullPoints => _data?.Ship.HullPoints;

    /// <param name="camera">Tracks the mouse, which aims the turrets.</param>
    public void Begin(FightData data, ShipNode ship, CombatView combat, ShipCamera camera)
    {
        _data = data;
        _ship = ship;
        _combat = combat;
        _camera = camera;
        _fight = Fight.Start(data.Ship, data.Weapons, data.Targets, data.Arena.Pickups, data.Arena.Portal, data.Arena.LoosePieces, data.Arena.ShipStart);
        ship.SetHull(data.Ship);
        combat.ShipHull = data.Ship;
        Show(FightStep.Still(_fight));
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_data is null || _fight is null || _fight.Outcome is not null || _fight.Paused || _held)
        {
            return;
        }

        _input = ReadInput();
        var weapons = new WeaponInput(Input.IsMouseButtonPressed(MouseButton.Left), AimPoint(_fight.Ship));
        var step = _fight.Step(_input, weapons, _data.Ship, _data.Arena, delta);
        _fight = step.Fight;
        Show(step, delta);
        Stepped?.Invoke(step);
    }

    private ShipInput ReadInput()
    {
        var keys = ShipControls.Read();
        _drift = _drift.Step(keys.Drift, DriftToggles);
        return keys with { Drift = _drift.On };
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (_fight is null || inputEvent is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        if (WeaponKeys.SlotOf(key.PhysicalKeycode) is { } slot)
        {
            _fight = key.AltPressed ? _fight.ToggleSlot(slot) : _fight.SelectSlot(slot);
            GetViewport().SetInputAsHandled();
            return;
        }

        // Esc during the pause ends the pause, so it does not leave the fight by mistake (the arena handles Esc otherwise).
        var endsPause = _fight.Paused && key.IsAction("ui_cancel");
        if (key.PhysicalKeycode == PauseKey || endsPause)
        {
            TogglePause();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _ExitTree()
    {
        // The pause belongs to the fight: the screens after it must not start frozen.
        GetTree().Paused = false;
    }

    /// <summary>
    /// Starts or ends the tactical pause in Core and freezes or frees the scene tree to match, so the world's
    /// nodes (effects, dust, camera) stop with the fight; the arena keeps this node and the HUD running (Arena.tscn).
    /// </summary>
    private void TogglePause()
    {
        _fight = _fight!.TogglePause();
        GetTree().Paused = _fight.Paused;
    }

    /// <summary>
    /// Freezes the fight and the scene tree while the arena asks whether to give up, or frees them again; the tactical
    /// pause, if it was on, keeps the tree frozen.
    /// </summary>
    public void Hold(bool held)
    {
        _held = held;
        GetTree().Paused = held || _fight is { Paused: true };
    }

    /// <summary>Gives the fight up (<see cref="Fight.GiveUp"/>) and lets go of any hold; the arena then ends it.</summary>
    public void GiveUp()
    {
        Change(fight => fight.GiveUp());
        Hold(false);
    }

    /// <summary>Puts the ship somewhere else, keeping its energy; for the checks, which start it near a wall or an asteroid.</summary>
    public void Place(ShipState motion)
    {
        Change(fight => fight with { Ship = fight.Ship with { Motion = motion } });
    }

    /// <summary>Changes the fight as it stands; for the checks, which set up a situation (a ship in a turret's range, a decided fight).</summary>
    public void Change(Func<Fight, Fight> change)
    {
        if (_fight is null)
        {
            return;
        }

        _fight = change(_fight);
        Show(FightStep.Still(_fight));
    }

    /// <summary>The world point under the mouse; before the mouse first moved, the ship itself, which aims along the nose.</summary>
    private Vec2 AimPoint(Ship ship)
    {
        if (_camera?.Mouse is not { } mouse)
        {
            return ship.Motion.Position;
        }

        return (GetViewport().GetCanvasTransform().AffineInverse() * mouse).ToCore();
    }

    /// <param name="stepSeconds">How long the step ran; 0 for the fight as it stands, which moved nothing.</param>
    private void Show(FightStep step, double stepSeconds = 0)
    {
        var fight = step.Fight;
        var aimPoint = AimPoint(fight.Ship);
        _ship?.Show(fight.Ship, fight.Armament.Muzzles(fight.Ship.Motion, aimPoint), step.ShipHits, step.Reflections);
        if (_ship is not null)
        {
            _ship.Visible = fight.Outcome != FightOutcome.Fled;
        }

        _combat?.Show(step, Gunnery.LockPreview(fight.Armament, fight.Targets, aimPoint), stepSeconds);
        foreach (var hit in step.ShipHits)
        {
            ShipStruck?.Invoke(hit);
        }
    }
}
