using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>A weapon of kind "mine" (decision 0038): the "mine" object of a weapon in game/data/weapons.json.</summary>
/// <param name="Reload">Seconds from one mine to the next while the button is held.</param>
/// <param name="EnergyPerShot">Energy each mine takes from the shared bar; with less in the bar none is laid.</param>
/// <param name="Damage">Hull points the blast takes from every target in its radius.</param>
/// <param name="BlastRadius">Pixels from the blast's center to the edge of a target it still damages.</param>
/// <param name="ArmSeconds">Seconds after it is laid before a target can set it off.</param>
/// <param name="TriggerRadius">Pixels from the mine to the hull of a target that sets it off once it is armed.</param>
/// <param name="LifeSeconds">Seconds after it is laid when it blows up on its own; more than <paramref name="ArmSeconds"/>.</param>
/// <param name="Cap">Mines of one slot out at once; at the cap the slot lays no more until one of them has blown up.</param>
public sealed record MineParameters(
    [property: JsonPropertyName("reload"), JsonRequired] double Reload,
    [property: JsonPropertyName("energyPerShot"), JsonRequired] double EnergyPerShot,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("blastRadius"), JsonRequired] double BlastRadius,
    [property: JsonPropertyName("armSeconds"), JsonRequired] double ArmSeconds,
    [property: JsonPropertyName("triggerRadius"), JsonRequired] double TriggerRadius,
    [property: JsonPropertyName("lifeSeconds"), JsonRequired] double LifeSeconds,
    [property: JsonPropertyName("cap"), JsonRequired] int Cap)
{
    /// <param name="name">How error messages name this object, such as "weapons[9].mine".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.reload", Reload)
            ?? DataChecks.NonNegative($"{name}.energyPerShot", EnergyPerShot)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.blastRadius", BlastRadius)
            ?? DataChecks.NonNegative($"{name}.armSeconds", ArmSeconds)
            ?? DataChecks.Positive($"{name}.triggerRadius", TriggerRadius)
            ?? LifeError(name)
            ?? DataChecks.AtLeast($"{name}.cap", Cap, 1);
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
