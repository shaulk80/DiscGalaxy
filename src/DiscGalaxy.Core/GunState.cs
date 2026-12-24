namespace DiscGalaxy.Core;

/// <summary>
/// Where a gun, a mortar, a launcher, a mine layer or a thrower (<see cref="IFiringCycle"/>) is in its cycle: winding up (<see cref="WindUp"/> above 0), firing a
/// burst (<see cref="ShotsLeft"/> above 0), cooling down (<see cref="Cooldown"/> above 0), or ready, waiting for
/// the ship to come within reach. A wind-up once begun ends in a burst, and a burst once begun is fired whole.
/// </summary>
/// <param name="WindUp">Seconds of wind-up so far; 0 when not winding up.</param>
/// <param name="Cooldown">Seconds left before it can wind up again.</param>
/// <param name="ShotsLeft">Rounds of the burst still to fire after the last one.</param>
/// <param name="NextShot">Seconds until the burst's next round.</param>
public readonly record struct GunState(double WindUp, double Cooldown, int ShotsLeft = 0, double NextShot = 0)
{
    /// <summary>True while a burst is being fired.</summary>
    public bool Firing => ShotsLeft > 0;

    /// <summary>True from the start of a wind-up to the last round of its burst.</summary>
    public bool Signaling => WindUp > 0 || Firing;

    /// <summary>One step of the gun; at most one round a step.</summary>
    /// <param name="inReach">The ship is where a wind-up may start: in range, and for a fixed gun in its cone.</param>
    /// <param name="muzzle">Where a round fired in this step leaves and where it flies.</param>
    public GunStep Step(GunParameters gun, bool inReach, Muzzle muzzle, double deltaSeconds)
    {
        var step = Step(gun, inReach, deltaSeconds);
        if (step.Shot is null)
        {
            return new GunStep(step.Gun, null);
        }

        var round = new Round(muzzle.Position, (muzzle.Direction * gun.RoundSpeed) + muzzle.Velocity, gun.RoundSeconds, gun.Damage);
        return new GunStep(step.Gun, round, step.OpensBurst);
    }

    /// <summary>One step of the cycle alone, for a weapon that makes its own shots; at most one shot a step.</summary>
    /// <param name="inReach">The ship is where a wind-up may start.</param>
    public CycleStep Step(IFiringCycle cycle, bool inReach, double deltaSeconds)
    {
        if (Firing)
        {
            var wait = NextShot - deltaSeconds;
            return wait > 0 ? new CycleStep(this with { NextShot = wait }) : Fire(cycle, ShotsLeft, false);
        }

        if (Cooldown > 0)
        {
            return new CycleStep(this with { Cooldown = Math.Max(0, Cooldown - deltaSeconds) });
        }

        if (WindUp == 0 && !inReach)
        {
            return new CycleStep(this);
        }

        var windUp = WindUp + deltaSeconds;
        if (windUp < cycle.WindUp)
        {
            return new CycleStep(this with { WindUp = windUp });
        }

        return Fire(cycle, cycle.Shots, true);
    }

    /// <summary>The next shot of a burst of <paramref name="shots"/> still to fire; after the last, the cooldown starts.</summary>
    /// <param name="opens">True for the burst's first shot.</param>
    private static CycleStep Fire(IFiringCycle cycle, int shots, bool opens)
    {
        var left = shots - 1;
        var state = left > 0 ? new GunState(0, 0, left, cycle.ShotInterval) : new GunState(0, cycle.Cooldown);
        return new CycleStep(state, cycle.Shots - shots, opens);
    }
}
