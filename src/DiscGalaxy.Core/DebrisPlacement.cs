using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>Where one piece of debris lies, an entry of the "debris" list of an arena file (game/data/arenas).</summary>
/// <param name="Kind">The id of its kind in game/data/debris.json.</param>
/// <param name="X">Its middle, pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">Its middle, pixels from the arena center, positive down (south).</param>
/// <param name="Angle">Degrees it is turned, clockwise on the screen.</param>
/// <param name="Scale">Its size as a share of its kind's.</param>
public sealed record DebrisPlacement(
    [property: JsonPropertyName("kind"), JsonRequired] string Kind,
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("angle")] double Angle = 0,
    [property: JsonPropertyName("scale")] double Scale = 1)
{
    /// <summary>The piece it puts into the arena; null when its kind is unknown (<see cref="Error"/>).</summary>
    internal DebrisPiece? Piece(DebrisCatalog kinds)
    {
        return kinds.Find(Kind) is { } kind ? new DebrisPiece(kind, new Vec2(X, Y), Angle * Math.PI / 180, Scale) : null;
    }

    /// <param name="name">How error messages name this entry, such as "debris[2]".</param>
    /// <param name="arenaRadius">The piece must lie wholly inside the arena.</param>
    internal string? Error(string name, DebrisCatalog kinds, double arenaRadius)
    {
        return DataChecks.Text($"{name}.kind", Kind)
            ?? DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y)
            ?? DataChecks.Finite($"{name}.angle", Angle)
            ?? DataChecks.Positive($"{name}.scale", Scale)
            ?? PieceError(name, Piece(kinds), arenaRadius);
    }

    private string? PieceError(string name, DebrisPiece? piece, double arenaRadius)
    {
        return piece is null
            ? $"'{name}.kind' is '{Kind}', which is not in the debris data."
            : piece.Circles.Select(circle => ObstaclePlacement.Error(name, circle, arenaRadius)).FirstOrDefault(error => error is not null);
    }
}
