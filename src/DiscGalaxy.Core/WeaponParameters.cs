using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One weapon, an entry of the "weapons" list of game/data/weapons.json (decision 0007): an id that the hulls' slots
/// name (game/data/hulls.json), a name for the screens, a kind, the mounts it fits, whether it is built into a hull or
/// heavy, and the object of that kind with the weapon's values.
/// </summary>
/// <param name="Id">Unique key, such as "autocannon".</param>
/// <param name="Name">Shown to the player, such as "Autocannon".</param>
/// <param name="Kind">How it behaves: "cannon", "beam", "missile", "mine" or "shell".</param>
/// <param name="Fits">The mounts it can go on ("fits" list of "turret" and "fixed", at least one; decision 0029).</param>
/// <param name="Cannon">The values of a cannon; required when the kind is "cannon".</param>
/// <param name="Beam">The values of a beam; required when the kind is "beam".</param>
/// <param name="Missile">The values of a blast missile; required when the kind is "missile".</param>
/// <param name="Mine">The values of a mine layer; required when the kind is "mine" (decision 0038).</param>
/// <param name="Shell">The values of a shell gun; required when the kind is "shell" (decision 0040).</param>
/// <param name="BuiltIn">
/// A hull's own weapon, such as the fast hull's scatter gun ("builtIn": true; left out, false; decision 0032): it goes
/// only in a slot that starts with it, and such a slot holds nothing else.
/// </param>
/// <param name="Heavy">
/// A heavy weapon, such as the blast missile ("heavy": true; left out, false): a hull whose
/// <see cref="ShipParameters.HeavyWeapons"/> is false does not take it (decision 0032).
/// </param>
/// <param name="Sound">
/// The id in game/data/sounds.json of the sound each shot of a cannon, a launcher or a pulse beam, or each mine laid,
/// makes ("sound"; decision 0036); left out, the autocannon's, the blast missile's or the mine's by its kind
/// (<see cref="FightSounds"/>). For a
/// held beam, the loop it sounds as while it burns (decision 0037); left out, the beam's.
/// </param>
public sealed record WeaponParameters(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("kind"), JsonRequired, JsonConverter(typeof(JsonStringEnumConverter<WeaponKind>))] WeaponKind Kind,
    [property: JsonPropertyName("fits"), JsonRequired] IReadOnlyList<MountKind> Fits,
    [property: JsonPropertyName("cannon")] CannonParameters? Cannon = null,
    [property: JsonPropertyName("beam")] BeamParameters? Beam = null,
    [property: JsonPropertyName("missile")] MissileParameters? Missile = null,
    [property: JsonPropertyName("builtIn")] bool BuiltIn = false,
    [property: JsonPropertyName("heavy")] bool Heavy = false,
    [property: JsonPropertyName("sound")] string? Sound = null,
    [property: JsonPropertyName("mine")] MineParameters? Mine = null,
    [property: JsonPropertyName("shell")] ShellParameters? Shell = null)
{
    /// <summary>Seconds between shots of a cannon, a launcher, a pulse beam, a mine layer or a shell gun; 0 for a held beam, which has no reload.</summary>
    [JsonIgnore]
    public double Reload => Kind switch
    {
        WeaponKind.Cannon => Cannon?.Reload ?? 0,
        WeaponKind.Beam => Beam?.Reload ?? 0,
        WeaponKind.Missile => Missile?.Reload ?? 0,
        WeaponKind.Mine => Mine?.Reload ?? 0,
        WeaponKind.Shell => Shell?.Reload ?? 0,
        _ => 0,
    };

    /// <summary>A beam that burns while the button is held (not one that fires pulses): it has no reload and goes out when the bar runs dry.</summary>
    [JsonIgnore]
    public bool IsHeldBeam => Kind == WeaponKind.Beam && Beam is { IsHeld: true };

    /// <summary>Energy one shot or pulse costs, or for a held beam what it costs in a step of this length; before any combined-fire factor.</summary>
    public double EnergyCost(double deltaSeconds)
    {
        return Kind switch
        {
            WeaponKind.Cannon => Cannon?.EnergyPerShot ?? 0,
            WeaponKind.Beam => Beam?.EnergyCost(deltaSeconds) ?? 0,
            WeaponKind.Missile => Missile?.EnergyPerShot ?? 0,
            WeaponKind.Mine => Mine?.EnergyPerShot ?? 0,
            WeaponKind.Shell => Shell?.EnergyPerShot ?? 0,
            _ => 0,
        };
    }

    /// <summary>The weapon can go on a slot with this mount.</summary>
    public bool FitsOn(MountKind mount)
    {
        return Fits.Contains(mount);
    }

    /// <summary>The hull can carry the weapon: it is not heavy, or the hull takes heavy weapons.</summary>
    public bool IsCarriedBy(ShipParameters hull)
    {
        return !Heavy || hull.HeavyWeapons;
    }

    /// <param name="name">How error messages name this entry, such as "weapons[0]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Text($"{name}.name", Name)
            ?? FitsError(name)
            ?? (Sound is null ? null : DataChecks.Text($"{name}.sound", Sound))
            ?? KindError(name);
    }

    private string? FitsError(string name)
    {
        // "fits": null passes JsonRequired, and the enum converter also accepts numbers outside the enum.
        if (Fits is null || Fits.Count == 0 || !Fits.All(Enum.IsDefined))
        {
            return $"'{name}.fits' must be a list of at least one of \"turret\" and \"fixed\".";
        }

        return null;
    }

    private string? KindError(string name)
    {
        return Kind switch
        {
            WeaponKind.Cannon => Cannon is null ? DataChecks.Missing($"{name}.cannon") : Cannon.Error($"{name}.cannon"),
            WeaponKind.Beam => Beam is null ? DataChecks.Missing($"{name}.beam") : Beam.Error($"{name}.beam"),
            WeaponKind.Missile => Missile is null ? DataChecks.Missing($"{name}.missile") : Missile.Error($"{name}.missile"),
            WeaponKind.Mine => Mine is null ? DataChecks.Missing($"{name}.mine") : Mine.Error($"{name}.mine"),
            WeaponKind.Shell => Shell is null ? DataChecks.Missing($"{name}.shell") : Shell.Error($"{name}.shell"),

            // The enum converter also accepts numbers, so a value outside the enum can arrive here.
            _ => $"'{name}.kind' must be \"cannon\", \"beam\", \"missile\", \"mine\" or \"shell\".",
        };
    }
}
