namespace DiscGalaxy.Core;

/// <summary>
/// A mine a target laid (decision 0056): it lies still until it is armed, then creeps toward the player's ship, and blows
/// up when the ship comes near or its time runs out (<see cref="HostileMineField"/>). The ship's weapons can shoot it
/// (<see cref="IHostileOrdnance"/>); shot, it does no damage.
/// </summary>
/// <param name="Age">Seconds since it was laid.</param>
/// <param name="Hull">Hull points left; it is gone when they are.</param>
/// <param name="Attacker">Whose mine it is, for the result screen.</param>
/// <param name="Shooter">The index in <see cref="Fight.Targets"/> of the target that laid it, whose cap it counts for; null when unknown.</param>
public readonly record struct HostileMine(Vec2 Position, double Age, double Hull, LayerParameters Layer, DamageSource Attacker, int? Shooter = null) : IHostileOrdnance
{
    /// <summary>A fresh mine at the point.</summary>
    public static HostileMine Laid(Vec2 at, LayerParameters layer, DamageSource attacker)
    {
        return new HostileMine(at, 0, layer.MineHull, layer, attacker);
    }

    /// <summary>The ship near it sets it off, and it creeps toward the ship.</summary>
    public bool IsArmed => Age >= Layer.ArmSeconds;

    /// <summary>Its time ran out: it blows up on its own.</summary>
    public bool IsSpent => Age >= Layer.LifeSeconds;

    /// <summary>Seconds until it blows up on its own.</summary>
    public double SecondsLeft => Math.Max(0, Layer.LifeSeconds - Age);

    /// <summary>Zero: it bumps into nothing, so nothing asks how fast it creeps.</summary>
    public Vec2 Velocity => Vec2.Zero;

    public Circle Shape => new(Position, Layer.MineRadius);

    public double FullHull => Layer.MineHull;

    public bool IsBroken => Hull <= 0;

    public ITarget Damaged(double damage)
    {
        return this with { Hull = Math.Max(0, Hull - damage) };
    }

    /// <summary>One step toward the ship once it is armed; an asteroid on its way pushes it out, so it creeps round it.</summary>
    public HostileMine Crept(Vec2 ship, ArenaLayout arena, double deltaSeconds)
    {
        var toShip = ship - Position;
        var distance = toShip.Length;
        if (!IsArmed || distance == 0)
        {
            return this;
        }

        var step = Math.Min(Layer.CreepSpeed * deltaSeconds, distance);
        return this with { Position = Outside(Position + (toShip * (step / distance)), arena) };
    }

    DamageSource ITarget.Source(ShipAttack attack)
    {
        return Attacker;
    }

    /// <summary>The point pushed straight out of the asteroids the mine would lie on.</summary>
    private Vec2 Outside(Vec2 point, ArenaLayout arena)
    {
        var free = point;
        foreach (var asteroid in arena.Asteroids)
        {
            var offset = free - asteroid.Shape.Center;
            var room = asteroid.Radius + Layer.MineRadius;
            if (offset.Length > 0 && offset.Length < room)
            {
                free = asteroid.Shape.Center + (offset * (room / offset.Length));
            }
        }

        return free;
    }
}
