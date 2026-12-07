using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The Rustborn raider of game/data/enemies.json against the ship and the weapons in game/data (brief: stage 1 enemies).</summary>
public class RaiderDataTests
{
    private static T Read<T>(string file, Func<string, Result<T>> parse)
    {
        var result = parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)));
        Assert.True(result.IsSuccess, result.Error);
        return result.Value!;
    }

    private static EnemyKind Raider()
    {
        var kind = Read("enemies.json", EnemyCatalog.Parse).Find("rustborn-raider");
        Assert.NotNull(kind?.Raid);
        return kind;
    }

    /// <summary>Slightly faster than the ship, so it gets away, but slower than the afterburner, which catches it.</summary>
    [Fact]
    public void The_raider_outruns_the_ship_but_not_its_afterburner()
    {
        var ship = Read("ship.json", ShipParameters.Parse);

        var speed = Raider().Flight.MaxSpeed;

        Assert.InRange(speed, ship.MaxSpeed + 1, ship.Afterburner.MaxSpeed - 1);
    }

    /// <summary>It holds off within the autocannon's range, so steady long-range fire keeps it from repairing.</summary>
    [Fact]
    public void The_raider_holds_off_within_autocannon_range()
    {
        var cannon = Read("weapons.json", WeaponCatalog.Parse).Weapons.Single(weapon => weapon.Id == "autocannon").Cannon;
        var raid = Raider().Raid!;

        Assert.True(raid.HoldDistance + RaidPilot.HoldRadius(raid) < cannon?.Range, $"hold {raid.HoldDistance}, cannon {cannon?.Range}");
    }

    /// <summary>
    /// Its strike's ring lies outside its own hull, so it strikes before the hulls touch, and inside the ship's dash, so
    /// a dash sideways can still take the ship out of it.
    /// </summary>
    [Fact]
    public void The_strike_reaches_past_the_hull_but_not_past_a_dash()
    {
        var ship = Read("ship.json", ShipParameters.Parse);
        var raider = Raider();

        var radius = raider.Raid!.StrikeRadius;

        Assert.InRange(radius, raider.HullShape.Reach + 1, ship.Dash.Speed * ship.Dash.Seconds / 2);
    }

    /// <summary>It repairs, but only part of the damage, after a pause without hits.</summary>
    [Fact]
    public void The_raider_repairs_part_of_the_damage_after_a_pause()
    {
        var repair = Raider().Repair;

        Assert.NotNull(repair);
        Assert.InRange(repair.Share, 0.01, 0.99);
        Assert.True(repair.Delay > 0);
    }
}
