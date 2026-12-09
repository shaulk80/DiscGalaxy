using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Shots, blasts and bumps against the <see cref="TestEnemies.Gunship"/> at the origin, nose east: a box 80 by 40 px
/// with a front shield arc of radius 50 that covers 1 rad to each side of the nose. Steps of 0.1 s.
/// </summary>
public class GunshipHitTests
{
    private const double Step = 0.1;

    private static readonly ITarget[] Gunship = [TestEnemies.GunshipAtOrigin()];

    /// <summary>
    /// A round of 10 damage flies 300 px a step toward the center from 200 px out, at the angle from the nose: within
    /// 1 rad it stops on the arc (50 px out) and does no damage; beyond it meets the box: its side 20 px out, its back
    /// 40 px out, and at 1.2 rad the side a little ahead of the center.
    /// </summary>
    [Theory]
    [InlineData(0, HitTarget.Shield, 50, 100)]
    [InlineData(0.9, HitTarget.Shield, 50, 100)]
    [InlineData(-0.9, HitTarget.Shield, 50, 100)]
    [InlineData(1.2, HitTarget.Target, 21.458, 90)]
    [InlineData(Math.PI / 2, HitTarget.Target, 20, 90)]
    [InlineData(Math.PI, HitTarget.Target, 40, 90)]
    public void A_round_from_the_front_stops_on_the_shield_and_one_from_the_flank_or_back_hits_the_hull(double angle, HitTarget expected, double distance, double hull)
    {
        var round = new Round(Vec2.FromAngle(angle) * 200, Vec2.FromAngle(angle) * -3000, 1, 10);

        var resolved = RoundFlight.Step([round], Gunship, TestArenas.Open, Step);

        var hit = Assert.Single(resolved.Hits);
        Assert.Equal(expected, hit.Target);
        Assert.Equal(0, hit.TargetIndex);
        Assert.Equal(distance, hit.Position.Length, 3);
        Assert.Equal(hull, resolved.Targets[0].Hull);
    }

    [Fact]
    public void A_round_that_passes_beside_the_hull_misses_though_it_crosses_the_circle_through_its_corners()
    {
        var round = new Round(new Vec2(-200, 30), new Vec2(3000, 0), 1, 10);

        var resolved = RoundFlight.Step([round], Gunship, TestArenas.Open, Step);

        Assert.Empty(resolved.Hits);
        Assert.Single(resolved.Rounds);
    }

    /// <summary>A beam of 5 damage a step from the front ends on the arc; from the back it ends on the box and burns it.</summary>
    [Theory]
    [InlineData(300, -300, 50, HitTarget.Shield, 100)]
    [InlineData(-300, 300, -40, HitTarget.Target, 95)]
    public void A_beam_from_the_front_ends_on_the_shield_and_one_from_the_back_burns_the_hull(double fromX, double toX, double endX, HitTarget expected, double hull)
    {
        var shot = new BeamShot(new Segment(new Vec2(fromX, 0), new Vec2(toX, 0)), 5);

        var resolved = BeamStrike.Resolve([shot], Gunship, TestArenas.Open);

        Assert.Equal(new Vec2(endX, 0), Assert.Single(resolved.Beams).Ray.To);
        Assert.Equal(expected, Assert.Single(resolved.Hits).Target);
        Assert.Equal(hull, resolved.Targets[0].Hull);
    }

    /// <summary>
    /// <see cref="TestWeapons.Missile"/> (500 px/s, 8 damage in a radius of 50). Flying 50 px a step it explodes where it
    /// touches the arc or the box; with 0.01 s left it explodes 5 px on. A blast whose center is in front of the nose
    /// (within 1 rad) does no damage even though the box is within its radius; behind or beside it, it does.
    /// </summary>
    [Theory]
    [InlineData(90, 0, Math.PI, 1, HitTarget.Shield, 100)]
    [InlineData(-85, 0, 0, 1, HitTarget.Target, 92)]
    [InlineData(75, 0, 0, 0.01, HitTarget.Shield, 100)]
    [InlineData(-80, 0, Math.PI, 0.01, HitTarget.Target, 92)]
    [InlineData(0, 60, Math.PI / 2, 0.01, HitTarget.Target, 92)]
    public void A_blast_in_front_of_the_gunship_does_no_damage_and_one_behind_or_beside_it_does(double x, double y, double heading, double secondsLeft, HitTarget expected, double hull)
    {
        var missile = new Missile(new Vec2(x, y), heading, secondsLeft, null, TestWeapons.Missile.Missile!);

        var resolved = MissileFlight.Step([missile], Gunship, TestArenas.Open, Step);

        Assert.Single(resolved.Blasts);
        Assert.Equal(expected, Assert.Single(resolved.Hits).Target);
        Assert.Equal(hull, resolved.Targets[0].Hull);
    }

    /// <summary>
    /// The ship's diamond (reach 10) at (-45, 0) pokes its nose 5 px into the box's back: the ship takes 4/5 of the push
    /// (mass 4), the gunship the rest. At (46, 26), beside the box's front corner, the hulls do not touch.
    /// </summary>
    [Theory]
    [InlineData(-45, 0, -49, 0, 1, 0)]
    [InlineData(46, 26, 46, 26, 0, 0)]
    public void The_ship_bumps_off_the_hull_outline_and_moves_more_than_the_heavy_gunship(double shipX, double shipY, double expectedShipX, double expectedShipY, double gunshipX, double gunshipY)
    {
        var ship = new ShipState(new Vec2(shipX, shipY), Vec2.Zero, 0);

        var bump = TargetCollisions.Bump(ship, TestHulls.Shape(TestHulls.Diamond), Gunship, TestArenas.Open);

        Assert.Equal(expectedShipX, bump.Ship.Position.X, 9);
        Assert.Equal(expectedShipY, bump.Ship.Position.Y, 9);
        Assert.Equal(gunshipX, bump.Targets[0].Position.X, 9);
        Assert.Equal(gunshipY, bump.Targets[0].Position.Y, 9);
    }
}
