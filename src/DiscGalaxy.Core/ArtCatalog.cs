namespace DiscGalaxy.Core;

/// <summary>
/// The art values judged by eye, loaded from game/data/art (decision 0049): one file per effect, and one with the
/// colors that several effects share. How a shape is built stays in the drawing code.
/// </summary>
/// <param name="Colors">colors.json: what several effects share.</param>
/// <param name="Mortar">mortar.json: a hostile mortar's shells and marked spots.</param>
/// <param name="MendLink">mend-link.json: the link through which a mender repairs another enemy.</param>
/// <param name="HostileMine">hostile-mine.json: a target's mine and its trigger ring.</param>
/// <param name="HostileBranch">hostile-branch.json: a target's spinning thrown branch.</param>
/// <param name="Cloak">cloak.json: the shimmer of a cloaked enemy.</param>
/// <param name="Teleport">teleport.json: the mark of a teleport and its flashes.</param>
/// <param name="HullBar">hull-bar.json: the hull bars below the ships.</param>
/// <param name="Zoom">zoom.json: the zoom levels of the arena camera.</param>
/// <param name="Debris">debris.json: how dark the debris is drawn.</param>
/// <param name="Planet">planet.json: the colors of a planet and its haze.</param>
/// <param name="Star">star.json: the colors of an arena's star and its heat.</param>
public sealed record ArtCatalog(ArtColors Colors, MortarLook Mortar, MendLinkLook MendLink, HostileMineLook HostileMine, HostileBranchLook HostileBranch, CloakLook Cloak, TeleportLook Teleport, HullBarLook HullBar, ZoomLook Zoom, DebrisLook Debris, PlanetLook Planet, StarLook Star)
{
    private const string ColorsFile = "colors.json";

    private const string MortarFile = "mortar.json";

    private const string MendLinkFile = "mend-link.json";

    private const string HostileMineFile = "hostile-mine.json";

    private const string HostileBranchFile = "hostile-branch.json";

    private const string CloakFile = "cloak.json";

    private const string TeleportFile = "teleport.json";

    private const string HullBarFile = "hull-bar.json";

    private const string ZoomFile = "zoom.json";

    private const string DebrisFile = "debris.json";

    private const string PlanetFile = "planet.json";

    private const string StarFile = "star.json";

    private static readonly IReadOnlyList<string> FileNames = [ColorsFile, MortarFile, MendLinkFile, HostileMineFile, HostileBranchFile, CloakFile, TeleportFile, HullBarFile, ZoomFile, DebrisFile, PlanetFile, StarFile];

    /// <param name="files">Every file of the folder, in any order; one that no effect reads is refused, so a misspelled name does not go unnoticed.</param>
    public static Result<ArtCatalog> Parse(IReadOnlyList<DataFile> files)
    {
        var unknown = files.FirstOrDefault(file => !FileNames.Contains(file.Name));
        if (unknown is not null)
        {
            return Result<ArtCatalog>.Fail($"Art file {unknown.Name}: no effect reads it; the files are {string.Join(", ", FileNames)}.");
        }

        var colors = ParseFile<ArtColors>(files, ColorsFile, data => data.Error());
        var mortar = ParseFile<MortarLook>(files, MortarFile, data => data.Error());
        var mendLink = ParseFile<MendLinkLook>(files, MendLinkFile, data => data.Error());
        var hostileMine = ParseFile<HostileMineLook>(files, HostileMineFile, data => data.Error());
        var hostileBranch = ParseFile<HostileBranchLook>(files, HostileBranchFile, data => data.Error());
        var cloak = ParseFile<CloakLook>(files, CloakFile, data => data.Error());
        var teleport = ParseFile<TeleportLook>(files, TeleportFile, data => data.Error());
        var hullBar = ParseFile<HullBarLook>(files, HullBarFile, data => data.Error());
        var zoom = ParseFile<ZoomLook>(files, ZoomFile, data => data.Error());
        var debris = ParseFile<DebrisLook>(files, DebrisFile, data => data.Error());
        var planet = ParseFile<PlanetLook>(files, PlanetFile, data => data.Error());
        var star = ParseFile<StarLook>(files, StarFile, data => data.Error());
        if (colors.Value is null || mortar.Value is null || mendLink.Value is null || hostileMine.Value is null || hostileBranch.Value is null || cloak.Value is null || teleport.Value is null || hullBar.Value is null || zoom.Value is null || debris.Value is null || planet.Value is null || star.Value is null)
        {
            return Result<ArtCatalog>.Fail(colors.Error ?? mortar.Error ?? mendLink.Error ?? hostileMine.Error ?? hostileBranch.Error ?? cloak.Error ?? teleport.Error ?? hullBar.Error ?? zoom.Error ?? debris.Error ?? planet.Error ?? star.Error ?? "Art data did not load.");
        }

        return Result<ArtCatalog>.Ok(new ArtCatalog(colors.Value, mortar.Value, mendLink.Value, hostileMine.Value, hostileBranch.Value, cloak.Value, teleport.Value, hullBar.Value, zoom.Value, debris.Value, planet.Value, star.Value));
    }

    private static Result<T> ParseFile<T>(IReadOnlyList<DataFile> files, string name, Func<T, string?> error)
        where T : class
    {
        var file = files.FirstOrDefault(file => file.Name == name);
        return file is null ? Result<T>.Fail($"Art file {name} is missing.") : TuningData.Parse(file.Text, $"Art file {name}", error);
    }
}
