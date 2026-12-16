namespace DiscGalaxy.Core;

/// <summary>What a hull's signature system does (<see cref="SignatureParameters.Kind"/>, decision 0033).</summary>
public enum SignatureKind
{
    /// <summary>The balanced hull's: combined fire without its extra cost and a fast recharge, then the recharge stops for a while.</summary>
    Overcharge,

    /// <summary>The heavy hull's: an armored lunge at the mouse point; the hull's leading side deals heavy damage to the first target it meets.</summary>
    Ram,

    /// <summary>The fast hull's: a short window of a reflecting shield; a hostile round that meets it flies back at its shooter.</summary>
    Reflect,
}
