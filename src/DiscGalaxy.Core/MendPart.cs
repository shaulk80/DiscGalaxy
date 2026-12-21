using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Repairing another enemy through a link: the "mend" part of a phase in game/data/enemies.json (the Rustborn mender,
/// decision 0048). The enemy picks a patient (<see cref="Mending.PatientOf"/>), flies on the side of it away from the ship,
/// its gun silent, and once it has gone <see cref="Delay"/> seconds without a hit its link restores the patient's hull,
/// but never the damage that stays for good (<see cref="RepairState.Wear"/>). The part succeeds once the patient has
/// nothing left to restore and has not been hit for the delay either. It misses when it has no patient, when a hit
/// cuts its link, or when its time is up.
/// </summary>
/// <param name="Kinds">The ids of the enemies it can mend; each needs a "repair" object, whose share says how much of its damage can come back.</param>
/// <param name="Range">Pixels between the two within which the link holds.</param>
/// <param name="Distance">Pixels from the patient it keeps.</param>
/// <param name="Delay">Seconds without a hit before it links.</param>
/// <param name="PerSecond">Hull points the link restores per second.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other enemies too.</param>
/// <param name="MaxSeconds">The longest it lasts.</param>
public sealed record MendPart(
    [property: JsonPropertyName("kinds"), JsonRequired] IReadOnlyList<string> Kinds,
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("delay"), JsonRequired] double Delay,
    [property: JsonPropertyName("perSecond"), JsonRequired] double PerSecond,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("maxSeconds"), JsonRequired] double MaxSeconds) : IPhasePart
{
    /// <summary>How quickly it closes the gap to its place beside the patient: the share of the gap flown in a second.</summary>
    private const double CatchUpPerSecond = 2;

    /// <summary>Notes too whom it mends, and whether its link was on in this phase.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var phase = enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, Patient = Mending.PatientOf(enemy, this, around) };
        var links = Mending.Linked(enemy with { Phase = phase }, around.Targets);
        return phase with { Linked = phase.Linked || links };
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        if (enemy.Phase.Patient is not { } index || around.Targets[index] is not Enemy patient)
        {
            return PhaseOutcome.Miss;
        }

        var cut = enemy.Phase.Linked && enemy.Repair.Calm < Delay;
        if (cut || enemy.Phase.Seconds >= MaxSeconds)
        {
            return PhaseOutcome.Miss;
        }

        return patient.Restorable <= 0 && patient.Repair.Calm >= Delay ? PhaseOutcome.Success : PhaseOutcome.Going;
    }

    /// <summary>
    /// Keeps pace with the patient and closes the gap to its place beside it: the nose turns onto the flight that does
    /// both, bent around the asteroids and the ship, and the engine thrusts or brakes to its speed.
    /// </summary>
    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        if (enemy.Phase.Patient is not { } index)
        {
            return ShipInput.None;
        }

        var patient = around.Targets[index];
        var wanted = patient.Velocity + ((Place(enemy, patient, around) - enemy.Position) * CatchUpPerSecond);
        var way = EnemyPilot.Way(enemy, wanted, PassPilot.ShipAndAsteroids(enemy, around), Clearance, 0, around);
        var faces = Math.Abs(EnemyPilot.Gap(enemy, way)) < EnemyPilot.ThrustCone;
        var flies = faces && enemy.Velocity.Dot(way * (1 / way.Length)) < wanted.Length;
        return EnemyPilot.Turned(enemy, way, deltaSeconds) with { Thrust = flies ? 1 : 0, Brake = flies ? 0 : 1 };
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    public string? Error(string name)
    {
        return KindsError(name)
            ?? DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.Positive($"{name}.distance", Distance)
            ?? (Range > Distance ? null : $"'{name}.range' must be above 'distance'.")
            ?? DataChecks.NonNegative($"{name}.delay", Delay)
            ?? DataChecks.Positive($"{name}.perSecond", PerSecond)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.Positive($"{name}.maxSeconds", MaxSeconds);
    }

    /// <summary>The distance from the patient, on its side away from the ship, kept inside the wall and off the asteroids and other enemies.</summary>
    private Vec2 Place(Enemy enemy, ITarget patient, Surroundings around)
    {
        var fromShip = patient.Position - around.Ship.Position;
        var away = fromShip.Length > 0 ? fromShip * (1 / fromShip.Length) : Vec2.FromAngle(patient.Velocity.Angle);
        return EnemyPilot.Clear(enemy, Clearance, patient.Position + (away * Distance), around);
    }

    private string? KindsError(string name)
    {
        // "kinds": null passes JsonRequired, so it can be null here despite its type.
        if (Kinds is null || Kinds.Count == 0)
        {
            return $"'{name}.kinds' must be a list of at least one enemy id.";
        }

        return Kinds.Select((kind, index) => DataChecks.Text($"{name}.kinds[{index}]", kind)).FirstOrDefault(error => error is not null);
    }
}
