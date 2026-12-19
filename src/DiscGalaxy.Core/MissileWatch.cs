namespace DiscGalaxy.Core;

/// <summary>
/// Which of the ship's missiles an enemy reacts to (decision 0043): those locked on it, or on its swarm, that have
/// flown for its reaction time. One that arrives sooner, or has no lock, is never noticed.
/// </summary>
public static class MissileWatch
{
    /// <summary>The nearest noticed missile that is locked on the enemy itself; null for none.</summary>
    /// <param name="reaction">Seconds after its launch a missile is noticed; null for an enemy that does not react.</param>
    public static Missile? AtSelf(Enemy enemy, Surroundings around, double? reaction)
    {
        return Nearest(enemy, around, reaction, target => target == around.Self);
    }

    /// <summary>The nearest noticed missile that is locked on one of the enemy's swarm (<see cref="Swarm"/>), itself included; null for none.</summary>
    /// <param name="reaction">Seconds after its launch a missile is noticed; null for an enemy that does not react.</param>
    public static Missile? AtSwarm(Enemy enemy, Surroundings around, double? reaction)
    {
        return Nearest(enemy, around, reaction, target => around.Targets[target] is Enemy mate && Swarm.IsMate(enemy, mate));
    }

    private static Missile? Nearest(Enemy enemy, Surroundings around, double? reaction, Func<int, bool> isWatched)
    {
        if (reaction is not { } seconds)
        {
            return null;
        }

        return around.Missiles
            .Where(missile => missile.Target is { } target && target < around.Targets.Count && isWatched(target) && missile.SecondsFlown >= seconds)
            .Select(missile => (Missile?)missile)
            .MinBy(missile => (missile!.Value.Position - enemy.Position).Length);
    }
}
