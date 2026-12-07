namespace DiscGalaxy.Game;

/// <summary>The painter every arena node draws with: the sprite style of decision 0017.</summary>
public static class StylePainters
{
    public static StylePainter Current { get; } = new SpritePainter();
}
