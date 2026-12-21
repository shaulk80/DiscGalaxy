using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Circling the ship at a distance: the "skirmish" part of a phase in game/data/enemies.json (the pirate rocket boat,
/// decision 0047). The enemy flies at full thrust to a point <see cref="Distance"/> from the ship and <see cref="Lead"/>
/// farther round it than it is now, on the way it already flies, so it circles a ship that stays and draws away from one
/// that comes near. Its launcher (<see cref="EnemyKind.Launcher"/>) winds up whenever the ship is within its range,
/// wherever the nose points; from the wind-up to the salvo's last missile it coasts straight on, the moment to hit it.
/// Boats of one kind take turns (<see cref="TurnSeconds"/>), so their salvos arrive one after another and no single shield
/// covers them all. The part never ends by itself.
/// </summary>
/// <param name="Distance">Pixels from the ship it circles at.</param>
/// <param name="Lead">Radians round the ship that the point it flies to lies ahead of it.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other enemies too.</param>
/// <param name="TurnSeconds">Seconds after the last missile of another of its kind before it starts its own wind-up; left out, 0, it still waits out the other's salvo.</param>
public sealed record SkirmishPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("lead"), JsonRequired] double Lead,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("turnSeconds")] double TurnSeconds = 0) : IPhasePart
{
    /// <summary>Notes too whether it leaves the turn to another of its kind (<see cref="LeavesTurn"/>).</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, HoldsBack = LeavesTurn(enemy, around) };
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        if (enemy.Gun.Signaling)
        {
            return ShipInput.None;
        }

        return PassPilot.FlyTo(enemy, Goal(enemy, around), PassPilot.ShipAndAsteroids(enemy, around), Clearance, 0, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return !enemy.Phase.HoldsBack && Reaches(enemy, ship);
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? LeadError(name)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.NonNegative($"{name}.turnSeconds", TurnSeconds);
    }

    private static bool Reaches(Enemy enemy, ShipState ship)
    {
        return enemy.Kind.Launcher?.Reaches((ship.Position - enemy.Position).Length) ?? false;
    }

    /// <summary>
    /// True while another of its kind winds up or launches, or did so less than <see cref="TurnSeconds"/> ago. When two are
    /// ready in the same step, the one listed first in the fight takes the turn.
    /// </summary>
    private bool LeavesTurn(Enemy enemy, Surroundings around)
    {
        for (var index = 0; index < around.Targets.Count; index++)
        {
            if (index != around.Self && around.Targets[index] is Enemy { IsBroken: false } mate && mate.Kind.Id == enemy.Kind.Id && HasTurn(mate, index < around.Self, around.Ship))
            {
                return true;
            }
        }

        return false;
    }

    /// <param name="isFirst">The mate comes before this enemy in the fight.</param>
    private bool HasTurn(Enemy mate, bool isFirst, ShipState ship)
    {
        if (mate.Gun.Signaling)
        {
            return true;
        }

        if (mate.Gun.Cooldown > 0)
        {
            return mate.Kind.Launcher is { } launcher && launcher.Cooldown - mate.Gun.Cooldown < TurnSeconds;
        }

        return isFirst && Reaches(mate, ship);
    }

    /// <summary>The point ahead round the ship, kept inside the wall and off the asteroids and other enemies.</summary>
    private Vec2 Goal(Enemy enemy, Surroundings around)
    {
        var fromShip = enemy.Position - around.Ship.Position;
        var way = fromShip.Cross(enemy.Velocity) < 0 ? -1 : 1;
        var bearing = fromShip.Angle + (way * Lead);
        return EnemyPilot.Clear(enemy, Clearance, around.Ship.Position + (Vec2.FromAngle(bearing) * Distance), around);
    }

    /// <summary>Half a turn and more would send it across the ship to the other side.</summary>
    private string? LeadError(string name)
    {
        if (double.IsFinite(Lead) && Lead > 0 && Lead < Math.PI)
        {
            return null;
        }

        return $"'{name}.lead' must be a number above 0 and below pi.";
    }
}
