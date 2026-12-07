namespace DiscGalaxy.Game;

/// <summary>
/// The painter every arena node draws with. Line art is the style since decision 0003; during the M5 spike the style
/// picked on the loadout screen (<see cref="SpikeSettings.Style"/>) chooses it. Nodes take the painter when the arena
/// is created, so a pick applies from the next fight.
/// </summary>
public static class StylePainters
{
    private static readonly StylePainter LineArt = new LineArtPainter();

    private static readonly StylePainter RichLineArt = new RichLineArtPainter();

    private static readonly StylePainter Sprites = new SpritePainter();

    public static StylePainter Current => SpikeSettings.Style switch
    {
        SpikeStyle.RichLineArt => RichLineArt,
        SpikeStyle.Sprites => Sprites,
        _ => LineArt,
    };
}
