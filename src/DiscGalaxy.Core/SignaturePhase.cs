namespace DiscGalaxy.Core;

/// <summary>Where the ship's signature system stands (<see cref="Signature.Phase"/>), for the HUD.</summary>
public enum SignaturePhase
{
    /// <summary>F starts it, if the bar holds its price.</summary>
    Ready,

    /// <summary>It runs.</summary>
    Running,

    /// <summary>It stopped running and its aftermath lasts (Overcharge: the bar does not recharge).</summary>
    Afterward,

    /// <summary>It waits for its cooldown.</summary>
    Cooling,
}
