namespace DiscGalaxy.Core;

/// <summary>The pilot's weapon intent for one step: the fire button held, and the world point the turrets aim at.</summary>
public readonly record struct WeaponInput(bool Fire, Vec2 Aim)
{
    /// <summary>Not firing; the aim does not matter then.</summary>
    public static WeaponInput None => new(false, Vec2.Zero);
}
