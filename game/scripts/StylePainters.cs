using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>One shared painter per visual style.</summary>
public static class StylePainters
{
    private static readonly StylePainter LineArt = new LineArtPainter();

    private static readonly StylePainter FlatShapes = new FlatShapesPainter();

    private static readonly StylePainter PixelArt = new PixelArtPainter();

    public static StylePainter For(VisualStyle style)
    {
        return style switch
        {
            VisualStyle.FlatShapes => FlatShapes,
            VisualStyle.PixelArt => PixelArt,
            _ => LineArt,
        };
    }
}
