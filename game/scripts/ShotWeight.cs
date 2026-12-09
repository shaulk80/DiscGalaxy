using System;

namespace DiscGalaxy.Game;

/// <summary>
/// How heavy a shot looks, from its damage in the data: the autocannon's round (5 damage) is 1, a heavier round is
/// thicker and brighter, its muzzle flash larger. Grows with the square root, so a gunship's 25-damage round looks
/// about twice the autocannon's, not five times; clamped so no shot is lost or fills the screen.
/// </summary>
public static class ShotWeight
{
    /// <summary>Damage of a shot of weight 1: the autocannon's (game/data/weapons.json).</summary>
    private const double ReferenceDamage = 5;

    private const float Lightest = 0.75f;

    private const float Heaviest = 2.5f;

    public static float Of(double damage)
    {
        return Math.Clamp((float)Math.Sqrt(Math.Max(damage, 0) / ReferenceDamage), Lightest, Heaviest);
    }
}
