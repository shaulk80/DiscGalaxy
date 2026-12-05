namespace DiscGalaxy.Core;

/// <summary>
/// Where a turret's gun (<see cref="DroneGun"/>) is in its cycle: winding up (<see cref="WindUp"/> above 0),
/// cooling down (<see cref="Cooldown"/> above 0), or ready, waiting for the ship to come within range.
/// </summary>
/// <param name="WindUp">Seconds of wind-up so far; 0 when not winding up.</param>
/// <param name="Cooldown">Seconds left before it can wind up again.</param>
public readonly record struct GunState(double WindUp, double Cooldown)
{
    /// <summary>One step toward the ship at <paramref name="target"/>.</summary>
    /// <param name="position">The turret's center.</param>
    public GunStep Step(DroneGun gun, Vec2 position, Vec2 target, double deltaSeconds)
    {
        if (Cooldown > 0)
        {
            return new GunStep(this with { Cooldown = Math.Max(0, Cooldown - deltaSeconds) }, null);
        }

        var offset = target - position;
        if (WindUp == 0 && offset.Length > gun.Range)
        {
            return new GunStep(this, null);
        }

        var windUp = WindUp + deltaSeconds;
        if (windUp < gun.WindUp)
        {
            return new GunStep(this with { WindUp = windUp }, null);
        }

        var direction = offset.Length > 0 ? offset * (1 / offset.Length) : new Vec2(1, 0);
        var round = new Round(position, direction * gun.RoundSpeed, gun.RoundSeconds, gun.Damage);
        return new GunStep(new GunState(0, gun.Cooldown), round);
    }
}
