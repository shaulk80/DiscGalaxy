using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A mine layer, the "layer" object of an enemy in game/data/enemies (the Choir minelayer, decision 0056). After a
/// visible wind-up it lays a string of mines (<see cref="HostileMine"/>), one after another where the enemy then is. They
/// hurt only the player's ship.
/// </summary>
/// <param name="Range">Pixels from the enemy to the ship's center within which a wind-up starts.</param>
/// <param name="WindUp">Seconds from the start of the wind-up to the first mine.</param>
/// <param name="Cooldown">Seconds after the last mine of a string before the next wind-up can start.</param>
/// <param name="Damage">Damage of one mine's blast.</param>
/// <param name="BlastRadius">Pixels from the mine to the edge of the ship's hull, or of its raised shield, that the blast still reaches; at least <paramref name="TriggerRadius"/>.</param>
/// <param name="TriggerRadius">Pixels from an armed mine to the ship's hull, or its raised shield, that sets it off.</param>
/// <param name="ArmSeconds">Seconds after it is laid before the ship can set it off and it starts to creep; 0 for one armed as it is laid.</param>
/// <param name="LifeSeconds">Seconds after it is laid when it blows up on its own; more than <paramref name="ArmSeconds"/>.</param>
/// <param name="CreepSpeed">Pixels per second an armed mine moves toward the ship; 0 for one that lies still.</param>
/// <param name="MineHull">Hull points of one mine: the damage that shoots it.</param>
/// <param name="MineRadius">Pixels around a mine's position that the ship's shots and blasts hit it in.</param>
/// <param name="Cap">Mines of one enemy out at once; it starts no string that would pass it.</param>
/// <param name="Shots">Mines in a string; left out, 1.</param>
/// <param name="ShotInterval">Seconds between the mines of a string; needed when there is more than one.</param>
/// <param name="Sound">The id in game/data/sounds.json of the sound each mine makes as it is laid; left out, the sound of the ship's own (<see cref="FightSounds.Mine"/>).</param>
/// <param name="WindUpSound">The id of the sound its wind-up makes; left out, a light or a heavy gun's by the damage of its mines.</param>
/// <param name="Muzzle">The middle of its hatch in the hull's frame, as its sprite shows it: the mines leave there and the wind-up glows there (<see cref="Enemy.MuzzlePoint"/>); left out, the hull's center.</param>
public sealed record LayerParameters(
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("windUp"), JsonRequired] double WindUp,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("blastRadius"), JsonRequired] double BlastRadius,
    [property: JsonPropertyName("triggerRadius"), JsonRequired] double TriggerRadius,
    [property: JsonPropertyName("armSeconds"), JsonRequired] double ArmSeconds,
    [property: JsonPropertyName("lifeSeconds"), JsonRequired] double LifeSeconds,
    [property: JsonPropertyName("creepSpeed"), JsonRequired] double CreepSpeed,
    [property: JsonPropertyName("mineHull"), JsonRequired] double MineHull,
    [property: JsonPropertyName("mineRadius"), JsonRequired] double MineRadius,
    [property: JsonPropertyName("cap"), JsonRequired] int Cap,
    [property: JsonPropertyName("shots")] int Shots = 1,
    [property: JsonPropertyName("shotInterval")] double ShotInterval = 0,
    [property: JsonPropertyName("sound")] string? Sound = null,
    [property: JsonPropertyName("windUpSound")] string? WindUpSound = null,
    [property: JsonPropertyName("muzzle")] HullPoint? Muzzle = null) : IFiringCycle
{
    /// <summary>True when the layer may start a wind-up at a ship that far away.</summary>
    public bool Reaches(double distance)
    {
        return distance <= Range;
    }

    /// <summary>True when a whole string more stays within the cap.</summary>
    /// <param name="minesOut">How many mines of the enemy are out.</param>
    public bool HasRoom(int minesOut)
    {
        return minesOut + Shots <= Cap;
    }

    /// <param name="name">How error messages name this object, such as "layer".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.Positive($"{name}.windUp", WindUp)
            ?? DataChecks.NonNegative($"{name}.cooldown", Cooldown)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.triggerRadius", TriggerRadius)
            ?? DataChecks.AtLeast($"{name}.blastRadius", BlastRadius, TriggerRadius)
            ?? DataChecks.NonNegative($"{name}.armSeconds", ArmSeconds)
            ?? LifeError(name)
            ?? DataChecks.NonNegative($"{name}.creepSpeed", CreepSpeed)
            ?? DataChecks.Positive($"{name}.mineHull", MineHull)
            ?? DataChecks.Positive($"{name}.mineRadius", MineRadius)
            ?? DataChecks.AtLeast($"{name}.shots", Shots, 1)
            ?? DataChecks.AtLeast($"{name}.cap", Cap, Shots)
            ?? (Shots > 1 ? DataChecks.Positive($"{name}.shotInterval", ShotInterval) : null)
            ?? (Sound is null ? null : DataChecks.Text($"{name}.sound", Sound))
            ?? (WindUpSound is null ? null : DataChecks.Text($"{name}.windUpSound", WindUpSound))
            ?? Muzzle?.Error($"{name}.muzzle");
    }

    private string? LifeError(string name)
    {
        if (double.IsFinite(LifeSeconds) && LifeSeconds > ArmSeconds)
        {
            return null;
        }

        return $"'{name}.lifeSeconds' must be a number greater than 'armSeconds'.";
    }
}
