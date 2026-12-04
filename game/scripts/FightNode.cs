using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Runs the fight: each physics step it reads the flight keys (<see cref="ShipControls"/>), the left mouse button
/// and the mouse aim, steps the Core <see cref="Fight"/> (ship, weapons, drones, rounds), and hands the result to
/// the ship and the combat view to draw. It stays still until <see cref="Begin"/> gives it its data.
/// </summary>
public partial class FightNode : Node
{
    private FightData? _data;

    private Fight? _fight;

    private ShipInput _input = ShipInput.None;

    private ShipNode? _ship;

    private CombatView? _combat;

    private ShipCamera? _camera;

    /// <summary>The fight after the last physics step, or null before it began; read by the gunnery check.</summary>
    public Fight? State => _fight;

    /// <summary>Motion, energy and afterburner after the last physics step; read by the HUD and the flight check.</summary>
    public Ship Current => _fight?.Ship ?? default;

    /// <summary>True while the pilot holds the drift key, so flight assist is off.</summary>
    public bool Drifting => _input.Drift;

    /// <summary>The speed limit from the ship data, or null before the fight began.</summary>
    public double? MaxSpeed => _data?.Ship.MaxSpeed;

    /// <param name="camera">Tracks the mouse, which aims the turrets.</param>
    public void Begin(FightData data, ShipNode ship, CombatView combat, ShipCamera camera)
    {
        _data = data;
        _ship = ship;
        _combat = combat;
        _camera = camera;
        _fight = Fight.Start(data.Ship, data.Weapons, data.Arena);
        ship.SetHull(data.Ship.HullShape);
        Show([], []);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_data is null || _fight is null)
        {
            return;
        }

        _input = ShipControls.Read();
        var weapons = new WeaponInput(Input.IsMouseButtonPressed(MouseButton.Left), AimPoint(_fight.Ship));
        var step = _fight.Step(_input, weapons, _data.Ship, _data.Arena, delta);
        _fight = step.Fight;
        Show(step.Hits, step.Beams);
    }

    /// <summary>Puts the ship somewhere else, keeping its energy; for the checks, which start it near a wall or an asteroid.</summary>
    public void Place(ShipState motion)
    {
        if (_fight is null)
        {
            return;
        }

        _fight = _fight with { Ship = _fight.Ship with { Motion = motion } };
        Show([], []);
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

    private void Show(IReadOnlyList<ShotHit> hits, IReadOnlyList<Segment> beams)
    {
        if (_fight is null)
        {
            return;
        }

        var aim = Gunnery.AimDirection(_fight.Ship.Motion, AimPoint(_fight.Ship));
        _ship?.Show(_fight.Ship, aim);
        _combat?.Show(_fight, hits, beams);
    }
}
