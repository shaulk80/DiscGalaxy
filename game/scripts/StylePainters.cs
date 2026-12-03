namespace DiscGalaxy.Game;

/// <summary>
/// The painter every arena node draws with: line art, the one visual style since decision 0003. A real second
/// style would be another <see cref="StylePainter"/> chosen here.
/// </summary>
public static class StylePainters
{
    public static StylePainter Default { get; } = new LineArtPainter();
}
