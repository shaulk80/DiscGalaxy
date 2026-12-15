using Godot;

namespace DiscGalaxy.Game;

/// <summary>The colors of the signature system, shared by its HUD mark, the energy bar and the ship's look (decision 0033).</summary>
public static class SignatureColors
{
    /// <summary>Overcharge running: an electric gold.</summary>
    public static readonly Color Overcharge = new(1f, 0.8f, 0.25f);

    /// <summary>Overcharge's aftermath, when the bar does not recharge: a dull grey.</summary>
    public static readonly Color Stalled = new(0.45f, 0.47f, 0.52f);
}
