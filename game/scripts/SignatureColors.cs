using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>The colors of the signature systems, shared by their HUD mark, the energy bar and the ship's look (decisions 0033 to 0035).</summary>
public static class SignatureColors
{
    /// <summary>Overcharge running: an electric gold.</summary>
    public static readonly Color Overcharge = new(1f, 0.8f, 0.25f);

    /// <summary>The energy bar does not recharge, in Overcharge's aftermath or while the shield is up: a dull grey.</summary>
    public static readonly Color Stalled = new(0.45f, 0.47f, 0.52f);

    /// <summary>Ram running: the hot orange of glowing armor.</summary>
    public static readonly Color Ram = new(1f, 0.45f, 0.15f);

    /// <summary>Reflect running: a pale mint mirror, apart from the shield's blue and the portal's violet.</summary>
    public static readonly Color Reflect = new(0.7f, 1f, 0.85f);

    /// <summary>The color of the system while it runs, by its kind.</summary>
    public static Color Running(SignatureKind? kind)
    {
        return kind switch
        {
            SignatureKind.Ram => Ram,
            SignatureKind.Reflect => Reflect,
            _ => Overcharge,
        };
    }
}
