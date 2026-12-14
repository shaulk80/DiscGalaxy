using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class HardpointTests
{
    private static readonly Vec2 ShipPosition = new(100, 50);

    private static readonly Vec2 ShipVelocity = new(30, -20);

    [Theory]
    [InlineData(MountKind.Turret, 10, 5, 0, 110, 85, 110, 55, 0, 1)]
    [InlineData(MountKind.Turret, 0, -10, 0, 140, 40, 100, 40, 1, 0)]
    [InlineData(MountKind.Turret, 10, 5, Math.PI / 2, 95, 0, 95, 60, 0, -1)]
    [InlineData(MountKind.Turret, 10, 5, Math.PI / 2, 95, 60, 95, 60, 0, 1)]
    [InlineData(MountKind.Fixed, 10, 5, 0, 110, 85, 110, 55, 1, 0)]
    [InlineData(MountKind.Fixed, 10, 5, Math.PI / 2, 0, 0, 95, 60, 0, 1)]
    public void A_shot_leaves_from_the_pod_turned_with_the_ship_a_turret_toward_the_aim_a_fixed_mount_along_the_nose(
        MountKind mount, double podX, double podY, double heading, double aimX, double aimY, double expectedX, double expectedY, double expectedDirectionX, double expectedDirectionY)
    {
        var ship = new ShipState(ShipPosition, ShipVelocity, heading);

        var muzzle = new Hardpoint(new Vec2(podX, podY), mount).Muzzle(ship, new Vec2(aimX, aimY));

        Assert.Equal(expectedX, muzzle.Position.X, 9);
        Assert.Equal(expectedY, muzzle.Position.Y, 9);
        Assert.Equal(expectedDirectionX, muzzle.Direction.X, 9);
        Assert.Equal(expectedDirectionY, muzzle.Direction.Y, 9);
        Assert.Equal(ShipVelocity, muzzle.Velocity);
    }

    [Fact]
    public void Two_turrets_aim_from_their_own_pods_so_their_lines_meet_at_the_aim()
    {
        var ship = new ShipState(Vec2.Zero, Vec2.Zero, 0);
        var aim = new Vec2(200, 0);
        var armament = Armament.Loaded(
            [TestWeapons.Cannon, TestWeapons.Cannon],
            [new Hardpoint(new Vec2(0, -20), MountKind.Turret), new Hardpoint(new Vec2(0, 20), MountKind.Turret)]);

        var muzzles = armament.Muzzles(ship, aim);

        Assert.All(muzzles, muzzle => Assert.Equal(0, (aim - muzzle.Position).Cross(muzzle.Direction), 9));
        Assert.Equal(-muzzles[0].Direction.Y, muzzles[1].Direction.Y, 9);
        Assert.True(muzzles[0].Direction.Y > 0);
    }

    [Fact]
    public void A_slot_past_the_hulls_hardpoints_fires_from_the_center_as_a_turret()
    {
        var armament = Armament.Loaded([TestWeapons.Cannon, TestWeapons.Missile], [new Hardpoint(new Vec2(0, -4), MountKind.Fixed)]);

        Assert.Equal([new Hardpoint(new Vec2(0, -4), MountKind.Fixed), default], armament.Slots.Select(slot => slot.Hardpoint));
    }
}
