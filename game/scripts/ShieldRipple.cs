namespace DiscGalaxy.Game;

/// <summary>
/// A hit on a shield, rippling along it from where it struck (<see cref="ShieldRipples"/>). The place is an angle in
/// the owner's frame, so the ripple stays on the shield while the owner turns.
/// </summary>
/// <param name="Owner">Index of the target whose shield it struck; null for the player's ship.</param>
/// <param name="Angle">Radians from the owner's heading to where it struck.</param>
/// <param name="Age">Seconds since the hit.</param>
/// <param name="Duration">Seconds it is drawn.</param>
public sealed record ShieldRipple(int? Owner, float Angle, double Age, double Duration)
{
    /// <summary>0 at the hit, 1 when it is gone.</summary>
    public float Progress => (float)(Age / Duration);
}
