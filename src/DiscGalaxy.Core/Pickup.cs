namespace DiscGalaxy.Core;

/// <summary>One pickup during a fight: what it gives, where it lies, and how long until it is back after being taken.</summary>
/// <param name="Wait">Seconds until it is back; 0 while it lies ready.</param>
/// <param name="Respawn">Seconds it stays away once taken (<see cref="PickupValues.Respawn"/>).</param>
public readonly record struct Pickup(PickupKind Kind, Circle Shape, double Wait, double Respawn)
{
    public bool IsReady => Wait <= 0;

    /// <summary>How far it is on its way back, 0 just taken to 1 ready; for the ring that shows where and when it returns.</summary>
    public double Return => Respawn > 0 ? Math.Clamp(1 - (Wait / Respawn), 0, 1) : 1;
}
