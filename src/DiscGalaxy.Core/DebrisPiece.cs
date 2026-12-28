namespace DiscGalaxy.Core;

/// <summary>One piece of debris in an arena (<see cref="ArenaLayout.Pieces"/>): its kind, placed, turned and scaled (<see cref="DebrisPlacement"/>).</summary>
/// <param name="Position">Its middle, pixels from the arena center.</param>
/// <param name="Heading">Radians it is turned, clockwise on the screen.</param>
/// <param name="Scale">Its size as a share of its kind's.</param>
public sealed record DebrisPiece(DebrisKind Kind, Vec2 Position, double Heading, double Scale)
{
    /// <summary>What it is bumped, shot and flown around by, in the arena.</summary>
    public IReadOnlyList<Circle> Circles { get; } =
        [.. Kind.Circles.Select(circle => new Circle(Position + (circle.Shape.Center.Rotated(Heading) * Scale), circle.Radius * Scale))];

    /// <summary>
    /// One circle around all of them. Enemies steer around it (<see cref="ArenaLayout.Detours"/>): in the notch between two
    /// circles of a long piece one would be pushed back and forth and never get past.
    /// </summary>
    public Circle Around { get; } = new(Position, Kind.Circles.Max(circle => circle.Shape.Center.Length + circle.Radius) * Scale);
}
