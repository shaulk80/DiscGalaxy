namespace DiscGalaxy.Game;

/// <summary>Spike of M5: the art style candidates the arena can be drawn in (<see cref="SpikeSettings"/>).</summary>
public enum SpikeStyle
{
    /// <summary>Thin lines on near black, the style since decision 0003 (<see cref="LineArtPainter"/>).</summary>
    LineArt,

    /// <summary>Filled hulls, panel lines, engine glow, shaded asteroids and a star field (<see cref="RichLineArtPainter"/>).</summary>
    RichLineArt,

    /// <summary>Ship sprites, rock and backdrop rendered by an image model (<see cref="SpritePainter"/>).</summary>
    Sprites,
}
