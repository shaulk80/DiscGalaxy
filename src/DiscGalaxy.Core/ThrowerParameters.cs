using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A thrown weapon that comes back, the "thrower" object of an enemy in game/data/enemies (the Choir verger's spinning
/// branch, decision 0058). After a visible wind-up it leaves the nose straight ahead (<see cref="HostileBranch"/>), slows
/// down, stops at the end of its reach, hangs there for a moment and flies back to its thrower, gaining speed as it lost
/// it. It can hit the player's ship once on each way.
/// </summary>
/// <param name="Range">Pixels from the enemy to the ship's center within which a wind-up starts; at most <paramref name="Reach"/>.</param>
/// <param name="WindUp">Seconds from the start of the wind-up to the throw.</param>
/// <param name="Steady">Seconds before the throw in which the enemy no longer turns, so the line that warns of it stays where it is; at most <paramref name="WindUp"/>.</param>
/// <param name="Cooldown">Seconds after a throw before the next wind-up can start; it also waits for the branch to be back.</param>
/// <param name="Damage">Damage of one hit; a branch hits at most once on its way out and once on its way back.</param>
/// <param name="Radius">Pixels from the middle of the spinning branch to its rim.</param>
/// <param name="Reach">Pixels it flies out, unless an asteroid or the wall turns it back earlier.</param>
/// <param name="OutSeconds">Seconds it takes to its reach.</param>
/// <param name="HangSeconds">Seconds it hangs at the end of its reach before it flies back.</param>
/// <param name="Sound">The id in game/data/sounds.json of the sound of the throw; left out, a light or a heavy gun's by its damage.</param>
/// <param name="WindUpSound">The id of the sound its wind-up makes; left out, a light or a heavy gun's by its damage.</param>
/// <param name="Mirror">How the branch meets the ship's shots, thrown or held before the enemy's nose between throws (<see cref="BranchScreen"/>); left out, they pass through it.</param>
public sealed record ThrowerParameters(
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("windUp"), JsonRequired] double WindUp,
    [property: JsonPropertyName("steady"), JsonRequired] double Steady,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("reach"), JsonRequired] double Reach,
    [property: JsonPropertyName("outSeconds"), JsonRequired] double OutSeconds,
    [property: JsonPropertyName("hangSeconds"), JsonRequired] double HangSeconds,
    [property: JsonPropertyName("sound")] string? Sound = null,
    [property: JsonPropertyName("windUpSound")] string? WindUpSound = null,
    [property: JsonPropertyName("mirror")] MirrorParameters? Mirror = null) : IFiringCycle
{
    /// <summary>Rounds in which the aim closes in on the meeting point; more change it by less than a pixel or two.</summary>
    private const int AimRounds = 5;

    /// <summary>One: the enemy has one branch.</summary>
    [JsonIgnore]
    public int Shots => 1;

    [JsonIgnore]
    public double ShotInterval => 0;

    /// <summary>Its speed as it leaves, and the most it reaches on its way back: it slows down evenly to nothing at its reach.</summary>
    [JsonIgnore]
    public double TopSpeed => 2 * Reach / OutSeconds;

    /// <summary>How fast it loses its speed on its way out and gains it on its way back, pixels per second per second.</summary>
    [JsonIgnore]
    public double SpeedChange => TopSpeed / OutSeconds;

    /// <summary>True once the wind-up has come so far that the enemy no longer turns.</summary>
    /// <param name="windUp">Seconds of the wind-up so far (<see cref="GunState.WindUp"/>).</param>
    public bool IsSteady(double windUp)
    {
        return windUp > 0 && windUp >= WindUp - Steady;
    }

    /// <summary>True when a wind-up may start at a ship that far away.</summary>
    public bool Reaches(double distance)
    {
        return distance <= Range;
    }

    /// <summary>Pixels it has flown out so many seconds after the throw.</summary>
    public double FlownOut(double seconds)
    {
        var left = 1 - Math.Clamp(seconds / OutSeconds, 0, 1);
        return Reach * (1 - (left * left));
    }

    /// <summary>Seconds after the throw when it has flown out that far; its whole way out for a point at its reach or past it.</summary>
    public double SecondsTo(double distance)
    {
        return OutSeconds * (1 - Math.Sqrt(1 - Math.Clamp(distance / Reach, 0, 1)));
    }

    /// <summary>Its speed so many seconds after it started back.</summary>
    public double SpeedBack(double seconds)
    {
        return Math.Min(TopSpeed, SpeedChange * seconds);
    }

    /// <summary>
    /// Where a branch would meet a ship that flies straight on, thrown from the point after the enemy held steady. It
    /// flies along the line that warns of it, whatever its thrower's own motion, so that motion does not count.
    /// </summary>
    /// <param name="lead">The share of the ship's motion counted, 0 to 1 (<see cref="EnemyKind.AimLead"/>).</param>
    public Vec2 Target(Vec2 from, ShipState ship, double lead)
    {
        // The flight time depends on how far away the meeting point is, so each round corrects the last.
        var target = ship.Position;
        for (var round = 0; round < AimRounds; round++)
        {
            target = ship.Position + (ship.Velocity * (lead * (Steady + SecondsTo((target - from).Length))));
        }

        return target;
    }

    /// <param name="name">How error messages name this object, such as "thrower".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.Positive($"{name}.windUp", WindUp)
            ?? DataChecks.NonNegative($"{name}.steady", Steady)
            ?? (Steady <= WindUp ? null : $"'{name}.steady' must be at most 'windUp'.")
            ?? DataChecks.NonNegative($"{name}.cooldown", Cooldown)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.radius", Radius)
            ?? DataChecks.Positive($"{name}.reach", Reach)
            ?? (Range <= Reach ? null : $"'{name}.range' must be at most 'reach'.")
            ?? DataChecks.Positive($"{name}.outSeconds", OutSeconds)
            ?? DataChecks.NonNegative($"{name}.hangSeconds", HangSeconds)
            ?? (Sound is null ? null : DataChecks.Text($"{name}.sound", Sound))
            ?? (WindUpSound is null ? null : DataChecks.Text($"{name}.windUpSound", WindUpSound))
            ?? Mirror?.Error($"{name}.mirror");
    }
}
