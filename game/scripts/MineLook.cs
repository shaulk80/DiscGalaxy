using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// How a mine, the ship's or a target's, looks now (decisions 0038 and 0056), from its age: while it arms, a dim light and an arc that closes around it;
/// once armed, a light that blinks, faster in its last seconds, each blink with a faint ring at its trigger radius.
/// </summary>
/// <param name="Arming">How far arming has come, 0 just laid to 1 armed.</param>
/// <param name="Blink">The armed light's strength now, 1 at the start of a blink fading to 0; 0 while it arms.</param>
/// <param name="TriggerRadius">Pixels from the mine to where a target sets it off.</param>
public readonly record struct MineLook(Vector2 Position, float Arming, float Blink, float TriggerRadius)
{
    /// <summary>Seconds from one blink to the next while armed.</summary>
    private const double BlinkPeriod = 0.8;

    /// <summary>Seconds from one blink to the next in the mine's last seconds.</summary>
    private const double HurryPeriod = 0.25;

    /// <summary>Seconds before the mine's time runs out when it starts to blink fast.</summary>
    private const double HurrySeconds = 3;

    /// <summary>Seconds a blink takes to fade.</summary>
    private const double BlinkSeconds = 0.14;

    public bool IsArmed => Arming >= 1;

    public static MineLook Of(Mine mine)
    {
        return At(mine.Position, mine.Age - mine.Weapon.ArmSeconds, mine.Weapon.ArmSeconds, mine.SecondsLeft, mine.Weapon.TriggerRadius);
    }

    public static MineLook Of(HostileMine mine)
    {
        return At(mine.Position, mine.Age - mine.Layer.ArmSeconds, mine.Layer.ArmSeconds, mine.SecondsLeft, mine.Layer.TriggerRadius);
    }

    /// <param name="armedFor">Seconds since it armed; below 0 while it arms.</param>
    private static MineLook At(Vec2 position, double armedFor, double armSeconds, double secondsLeft, double triggerRadius)
    {
        var arming = armedFor < 0 ? 1 + (armedFor / armSeconds) : 1;
        var blink = armedFor < 0 ? 0 : BlinkAt(armedFor, secondsLeft);
        return new MineLook(position.ToGodot(), (float)arming, (float)blink, (float)triggerRadius);
    }

    /// <summary>The light's strength <paramref name="armedFor"/> seconds after arming: a blink at once, then one a period.</summary>
    private static double BlinkAt(double armedFor, double secondsLeft)
    {
        var period = secondsLeft < HurrySeconds ? HurryPeriod : BlinkPeriod;
        var sinceBlink = armedFor % period;
        return sinceBlink < BlinkSeconds ? 1 - (sinceBlink / BlinkSeconds) : 0;
    }
}
