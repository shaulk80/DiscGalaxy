using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The colors several effects share, from game/data/art/colors.json; a color that one effect uses stays in that effect's file (decision 0049).</summary>
/// <param name="PlayerShot">The player's rounds and their muzzle flashes.</param>
/// <param name="HostileShot">The targets' shots, which hurt the player: rounds, the halo of their missiles, mortar shells and their marked spots, mines and their trigger rings, beams between enemies.</param>
/// <param name="MissileShot">The flash of the player's missile launches.</param>
/// <param name="Repair">Repairs: a mender's link and the hull ring of an enemy that is repaired.</param>
public sealed record ArtColors(
    [property: JsonPropertyName("playerShot"), JsonRequired] GlowColors PlayerShot,
    [property: JsonPropertyName("hostileShot"), JsonRequired] GlowColors HostileShot,
    [property: JsonPropertyName("missileShot"), JsonRequired] GlowColors MissileShot,
    [property: JsonPropertyName("repair"), JsonRequired] IReadOnlyList<double> Repair)
{
    internal string? Error()
    {
        return GlowError("playerShot", PlayerShot)
            ?? GlowError("hostileShot", HostileShot)
            ?? GlowError("missileShot", MissileShot)
            ?? DataChecks.Color("repair", Repair);
    }

    private static string? GlowError(string name, GlowColors? colors)
    {
        return colors is null ? DataChecks.Missing(name) : colors.Error(name);
    }
}
