using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A mortar, the "mortar" object of an enemy in game/data/enemies (the Brakk mortar, decision 0046). After a
/// visible wind-up it lobs a salvo, a shell for each of its <see cref="Spots"/>, one after another. Each shell marks the
/// spot where it will land, flies over everything on its way, and bursts there after <see cref="FlightSeconds"/>
/// (<see cref="MortarFire"/>). Its own blasts do not hurt it, so it shells a ship right beside it too.
/// </summary>
/// <param name="Range">Pixels from the mortar to the ship's center within which a wind-up starts.</param>
/// <param name="WindUp">Seconds from the start of the wind-up to the first shell.</param>
/// <param name="Cooldown">Seconds after the last shell of a salvo before the next wind-up can start.</param>
/// <param name="ShotInterval">Seconds between the shells of a salvo, and so between its bursts.</param>
/// <param name="FlightSeconds">Seconds from a shell's launch, when its spot is marked, to its burst, however far it flies.</param>
/// <param name="Damage">Damage of one burst.</param>
/// <param name="BlastRadius">Pixels from the burst to the edge of the ship's hull, or of its raised shield, that it still reaches.</param>
/// <param name="Spots">Where the shells of a salvo land, in the order they are lobbed; at least one.</param>
/// <param name="Sound">The id in game/data/sounds.json of the sound each shell makes as it leaves; left out, a gun's by its kind and weight (<see cref="FightSounds"/>).</param>
/// <param name="WindUpSound">The id of the sound its wind-up makes; left out, a light or a heavy gun's by the weight of its shots.</param>
/// <param name="Muzzle">The middle of its mouth in the hull's frame, as its sprite shows it: the shells leave there and the wind-up glows there (<see cref="Enemy.MuzzlePoint"/>); left out, the hull's center.</param>
public sealed record MortarParameters(
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("windUp"), JsonRequired] double WindUp,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown,
    [property: JsonPropertyName("shotInterval"), JsonRequired] double ShotInterval,
    [property: JsonPropertyName("flightSeconds"), JsonRequired] double FlightSeconds,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("blastRadius"), JsonRequired] double BlastRadius,
    [property: JsonPropertyName("spots"), JsonRequired] IReadOnlyList<MortarSpot> Spots,
    [property: JsonPropertyName("sound")] string? Sound = null,
    [property: JsonPropertyName("windUpSound")] string? WindUpSound = null,
    [property: JsonPropertyName("muzzle")] HullPoint? Muzzle = null) : IFiringCycle
{
    /// <summary>Below this speed, in pixels per second, a ship has no path to speak of, and its nose stands for it.</summary>
    private const double StillSpeed = 20;

    /// <summary>The shells of a salvo.</summary>
    [JsonIgnore]
    public int Shots => Spots.Count;

    /// <summary>True when the mortar may start a wind-up at a ship that far away.</summary>
    public bool Reaches(double distance)
    {
        return distance <= Range;
    }

    /// <summary>Where the shell lobbed now will land: its spot as the ship flies now.</summary>
    /// <param name="shot">The shell's place in the salvo, from 0.</param>
    /// <param name="aimLead">The share of the ship's motion the enemy counts in (<see cref="EnemyKind.AimLead"/>).</param>
    public Vec2 Target(int shot, ShipState ship, double aimLead)
    {
        var speed = ship.Velocity.Length;
        var path = Vec2.FromAngle(speed >= StillSpeed ? ship.Velocity.Angle : ship.Heading);
        return ship.Position + Spots[shot].Offset(path, speed * FlightSeconds * aimLead);
    }

    /// <param name="name">How error messages name this object, such as "mortar".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.Positive($"{name}.windUp", WindUp)
            ?? DataChecks.NonNegative($"{name}.cooldown", Cooldown)
            ?? DataChecks.Positive($"{name}.shotInterval", ShotInterval)
            ?? DataChecks.Positive($"{name}.flightSeconds", FlightSeconds)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.blastRadius", BlastRadius)
            ?? SpotsError($"{name}.spots")
            ?? (Sound is null ? null : DataChecks.Text($"{name}.sound", Sound))
            ?? (WindUpSound is null ? null : DataChecks.Text($"{name}.windUpSound", WindUpSound))
            ?? Muzzle?.Error($"{name}.muzzle");
    }

    private string? SpotsError(string name)
    {
        // "spots": null passes JsonRequired, so it can be null here despite its type.
        if (Spots is null || Spots.Count == 0)
        {
            return $"'{name}' must be a list of at least one spot.";
        }

        return DataChecks.Entries(name, Spots, (spot, entry) => spot.Error(entry));
    }
}
