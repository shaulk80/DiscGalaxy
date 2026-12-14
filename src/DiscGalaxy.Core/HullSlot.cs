using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One weapon slot of a hull, an entry of a hull's "slots" list in game/data/hulls.json (decision 0029): how it holds
/// its gun, where its gun pod sits, and the weapon it starts with.
/// </summary>
/// <param name="Mount">"turret" or "fixed"; only weapons that list this mount in their "fits" go in the slot.</param>
/// <param name="Pod">
/// The gun pod in ship coordinates (pixels from the center, nose along +X); it lies inside the hull. The bake marks
/// it on the blockout, and the slot's shots leave from it (<see cref="Hardpoint"/>).
/// </param>
/// <param name="Weapon">The id of the weapon in game/data/weapons.json that the slot holds until the player picks another.</param>
public sealed record HullSlot(
    [property: JsonPropertyName("mount"), JsonRequired] MountKind Mount,
    [property: JsonPropertyName("pod"), JsonRequired] HullPoint Pod,
    [property: JsonPropertyName("weapon"), JsonRequired] string Weapon)
{
    /// <summary>Where the slot fires from and how it aims.</summary>
    [JsonIgnore]
    public Hardpoint Hardpoint => new(Pod.Point, Mount);

    /// <param name="name">How error messages name this entry, such as "slots[0]".</param>
    /// <param name="hull">The hull outline the pod must lie in.</param>
    internal string? Error(string name, Polygon hull)
    {
        return MountError(name)
            ?? (Pod is null ? DataChecks.Missing($"{name}.pod") : PodError(name, hull))
            ?? DataChecks.Text($"{name}.weapon", Weapon);
    }

    private string? MountError(string name)
    {
        // The enum converter also accepts numbers, so a value outside the enum can arrive here.
        return Enum.IsDefined(Mount) ? null : $"'{name}.mount' must be \"turret\" or \"fixed\".";
    }

    private string? PodError(string name, Polygon hull)
    {
        return Pod.Error($"{name}.pod") ?? (hull.Contains(Pod.Point) ? null : $"'{name}.pod' must lie inside the hull.");
    }
}
