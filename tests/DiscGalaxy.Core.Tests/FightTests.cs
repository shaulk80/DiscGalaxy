using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Whole fight steps at 60 per second in an open arena with a still drone 400 px east of the start and one that
/// patrols 200 px north and back from (0, -300); the ship carries two <see cref="TestWeapons.Cannon"/>.
/// </summary>
public class FightTests
{
    private const double Step = 1.0 / 60;

    private static readonly ArenaLayout Arena = TestArenas.Open with
    {
        Drones =
        [
            new DronePlacement(400, 0, 10, 20),
            new DronePlacement(0, -300, 10, 20, new DronePatrol(0, -200, 100)),
        ],
    };

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static Fight Start()
    {
        return Fight.Start(Parameters, [TestWeapons.Cannon, TestWeapons.Cannon], Arena);
    }

    private static Fight Run(Fight fight, WeaponInput weapons, double seconds, List<ShotHit>? hits = null)
    {
        for (var step = 0; step < Math.Round(seconds / Step); step++)
        {
            var next = fight.Step(ShipInput.None, weapons, Parameters, Arena, Step);
            hits?.AddRange(next.Hits);
            fight = next.Fight;
        }

        return fight;
    }

    [Fact]
    public void A_fight_starts_with_loaded_slots_whole_drones_and_no_rounds()
    {
        var fight = Start();

        Assert.Equal([0.0, 0.0], fight.Armament.Slots.Select(slot => slot.ReloadLeft));
        Assert.Equal([20.0, 20.0], fight.Drones.Select(drone => drone.Hull));
        Assert.Empty(fight.Rounds);
        Assert.Empty(fight.Missiles);
        Assert.Equal(Parameters.Energy.Capacity, fight.Ship.Energy.Amount);
    }

    [Fact]
    public void Combined_fire_set_by_the_keys_stays_and_pays_the_ships_factor()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon, TestWeapons.Missile], Arena).SelectSlot(1).ToggleSlot(0);

        var fired = fight.Step(ShipInput.None, new WeaponInput(true, new Vec2(400, 0)), Parameters, Arena, Step).Fight;

        Assert.Equal(new ActiveSlots(3), fired.Armament.Active);
        Assert.Single(fired.Rounds);
        Assert.Single(fired.Missiles);
        Assert.Equal(70, fired.Ship.Energy.Amount, 9);
    }

    [Fact]
    public void Holding_missiles_on_a_still_drone_breaks_it_with_one_blast_per_reload()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Missile, TestWeapons.Cannon], Arena);
        var hits = new List<ShotHit>();

        // Launches at 0, 1 and 2 s; each flies 390 px at 500 px/s, so the third blast lands at about 2.8 s.
        var broken = Run(fight, new WeaponInput(true, new Vec2(400, 0)), 2.9, hits);

        Assert.True(broken.Drones[0].IsBroken);
        Assert.Equal(3, hits.Count(hit => hit.DroneIndex == 0));
        Assert.Single(hits, hit => hit.BrokeDrone);
        Assert.Equal(20, broken.Drones[1].Hull);
    }

    [Fact]
    public void A_locked_missile_turns_after_a_patrolling_drone_it_was_not_aimed_straight_at()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Missile, TestWeapons.Cannon], Arena);

        // The mouse is 90 px east of the patrolling drone (lock radius 100): a straight flight would pass it by.
        var launched = fight.Step(ShipInput.None, new WeaponInput(true, new Vec2(90, -300)), Parameters, Arena, Step).Fight;
        Assert.Equal(1, Assert.Single(launched.Missiles).Target);
        var blasts = new List<Blast>();
        for (var step = 0; step < 60 && blasts.Count == 0; step++)
        {
            var next = launched.Step(ShipInput.None, WeaponInput.None, Parameters, Arena, Step);
            blasts.AddRange(next.Blasts);
            launched = next.Fight;
        }

        Assert.Single(blasts);
        Assert.Equal(12, launched.Drones[1].Hull);
        Assert.Equal(20, launched.Drones[0].Hull);
    }

    [Fact]
    public void Holding_fire_on_a_still_drone_breaks_it_with_one_round_per_reload()
    {
        var hits = new List<ShotHit>();

        var fight = Run(Start(), new WeaponInput(true, new Vec2(400, 0)), 2, hits);

        Assert.True(fight.Drones[0].IsBroken);
        Assert.Equal(4, hits.Count(hit => hit.DroneIndex == 0));
        Assert.Single(hits, hit => hit.BrokeDrone);
        Assert.False(fight.Drones[1].IsBroken);
    }

    [Fact]
    public void Holding_the_beam_on_a_still_drone_burns_it_at_its_damage_per_second_and_ends_the_beam_at_the_drone()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Beam, TestWeapons.Cannon], Arena);
        var aim = new WeaponInput(true, new Vec2(400, 0));
        var last = fight.Step(ShipInput.None, aim, Parameters, Arena, Step);

        for (var step = 1; step < 60; step++)
        {
            last = last.Fight.Step(ShipInput.None, aim, Parameters, Arena, Step);
        }

        Assert.Equal(10, last.Fight.Drones[0].Hull, 6);
        Assert.Equal(new Segment(Vec2.Zero, new Vec2(390, 0)), Assert.Single(last.Beams));
        Assert.Equal(HitTarget.Drone, Assert.Single(last.Hits).Target);
        Assert.Empty(last.Fight.Rounds);
    }

    [Fact]
    public void Drones_follow_their_patrols_with_the_fight_time()
    {
        var fight = Run(Start(), WeaponInput.None, 1);

        Assert.Equal(1, fight.Seconds, 6);
        Assert.Equal(new Vec2(400, 0), fight.Drones[0].Position);
        Assert.Equal(-400, fight.Drones[1].Position.Y, 6);
    }

    [Fact]
    public void Ramming_a_drone_shoves_it_and_never_leaves_the_hull_inside_it()
    {
        var fight = Start();
        var thrust = ShipInput.None with { Thrust = 1 };

        for (var step = 0; step < 300; step++)
        {
            fight = fight.Step(thrust, WeaponInput.None, Parameters, Arena, Step).Fight;
            var hull = Parameters.HullShape.Placed(fight.Ship.Motion.Position, fight.Ship.Motion.Heading);
            var drone = fight.Drones[0];
            Assert.False(hull.Contains(drone.Position), $"Step {step}");
            Assert.True((hull.NearestPoint(drone.Position) - drone.Position).Length >= drone.Placement.Radius - 1e-6, $"Step {step}");
        }

        Assert.True(fight.Drones[0].Offset.X > 0, $"{fight.Drones[0].Offset}");
        Assert.True(fight.Ship.Motion.Position.X > 300, $"{fight.Ship.Motion.Position}");
    }

    [Fact]
    public void Firing_draws_from_the_shared_energy_bar()
    {
        var halfFull = Start() with { Ship = Start().Ship with { Energy = new EnergyBar(50, 100) } };
        var idle = Run(halfFull, WeaponInput.None, 0.25);

        var firing = Run(halfFull, new WeaponInput(true, new Vec2(0, 500)), 0.25);

        Assert.Equal(idle.Ship.Energy.Amount - 10, firing.Ship.Energy.Amount, 6);
        Assert.Single(firing.Rounds);
    }
}
