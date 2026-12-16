using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>The colors of the signature systems, shared by their HUD mark, the energy bar and the ship's look (decisions 0033, 0034).</summary>
public static class SignatureColors
{
    /// <summary>Overcharge running: an electric gold.</summary>
    public static readonly Color Overcharge = new(1f, 0.8f, 0.25f);

    /// <summary>Overcharge's aftermath, when the bar does not recharge: a dull grey.</summary>
    public static readonly Color Stalled = new(0.45f, 0.47f, 0.52f);

    /// <summary>Ram running: the hot orange of glowing armor.</summary>
    public static readonly Color Ram = new(1f, 0.45f, 0.15f);

    /// <summary>The color of the system while it runs, by its kind.</summary>
    public static Color Running(SignatureKind? kind)
    {
        return kind == SignatureKind.Ram ? Ram : Overcharge;
    }
}
