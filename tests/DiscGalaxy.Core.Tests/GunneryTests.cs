using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// A ship at the origin flying east at 100 px/s with a full bar, firing <see cref="TestWeapons.Cannon"/> unless a
/// test names other weapons; the first slot is active unless a test names the set. Combined fire costs 1.5 times.
/// </summary>
public class GunneryTests
{
    private const double Step = 0.1;

    private static readonly Ship Moving = Ship.Start(TestShipParameters.Default) with
    {
        Motion = new ShipState(Vec2.Zero, new Vec2(100, 0), 0),
    };

    /// <summary>Two drones of radius 10 east of the ship: one 40 px south of the x axis, one 120 px north of it.</summary>
    private static readonly IReadOnlyList<ITarget> Drones =
    [
        Drone.Start(new DronePlacement(300, 40, 10, 20)),
        Drone.Start(new DronePlacement(300, -120, 10, 20)),
    ];

    private const double CombinedFireFactor = 1.5;

    private static Volley Fire(Ship ship, IReadOnlyList<WeaponSlot> slots, WeaponInput input, int activeMask = 1)
    {
        return Gunnery.Fire(ship, new Armament(slots, new ActiveSlots(activeMask)), Drones, input, CombinedFireFactor, Step);
    }

    private static IReadOnlyList<WeaponSlot> CannonAndMissile(double cannonReloadLeft = 0)
    {
        return [new WeaponSlot(TestWeapons.Cannon, cannonReloadLeft), new WeaponSlot(TestWeapons.Missile, 0)];
    }

    [Fact]
    public void A_shot_flies_toward_the_aim_plus_the_ships_velocity_and_costs_energy_and_a_reload()
    {
        var volley = Fire(Moving, TestWeapons.Slots(0, 0), new WeaponInput(true, new Vec2(0, 300)));

        var round = Assert.Single(volley.Rounds);
        Assert.Equal(new Round(Vec2.Zero, new Vec2(100, 1000), 0.5, 5), round);
        Assert.Equal(90, volley.Ship.Energy.Amount);
        Assert.Equal(0.5, volley.Armament.Slots[0].ReloadLeft);
    }

    [Theory]
    [InlineData(false, 0, 100, 0)]
    [InlineData(true, 0.3, 100, 0)]
    [InlineData(true, 0.05, 100, 1)]
    [InlineData(true, 0, 9.9, 0)]
    [InlineData(true, 0, 10, 1)]
    public void A_shot_needs_the_button_a_loaded_weapon_and_the_energy(bool fire, double reloadLeft, double energy, int expectedRounds)
    {
        var ship = Moving with { Energy = new EnergyBar(energy, 100) };

        var volley = Fire(ship, TestWeapons.Slots(reloadLeft, 0), new WeaponInput(fire, new Vec2(300, 0)));

        Assert.Equal(expectedRounds, volley.Rounds.Count);
        Assert.Equal(expectedRounds == 0 ? energy : energy - 10, volley.Ship.Energy.Amount, 9);
    }

    [Fact]
    public void Every_slot_reloads_on_its_own_clock_and_only_the_active_one_fires()
    {
        var volley = Fire(Moving, TestWeapons.Slots(0.3, 0.25), new WeaponInput(true, new Vec2(300, 0)));

        Assert.Empty(volley.Rounds);
        Assert.Equal(0.2, volley.Armament.Slots[0].ReloadLeft, 9);
        Assert.Equal(0.15, volley.Armament.Slots[1].ReloadLeft, 9);
    }

    [Fact]
    public void A_beam_fires_a_ray_of_its_range_toward_the_aim_and_pays_per_second()
    {
        var volley = Fire(Moving, [new WeaponSlot(TestWeapons.Beam, 0)], new WeaponInput(true, new Vec2(0, -300)));

        Assert.Empty(volley.Rounds);
        var beam = Assert.Single(volley.Beams);
        Assert.Equal(new Segment(Vec2.Zero, new Vec2(0, -500)), beam.Ray);
        Assert.Equal(1, beam.Damage, 9);
        Assert.Equal(98, volley.Ship.Energy.Amount, 9);
    }

    [Theory]
    [InlineData(false, true, 100, 0, false)]
    [InlineData(true, false, 2, 1, false)]
    [InlineData(true, false, 1.9, 0, true)]
    [InlineData(true, true, 100, 0, true)]
    public void A_beam_that_ran_dry_stays_out_until_the_button_is_released(bool fire, bool lockedOut, double energy, int expectedBeams, bool expectedLockedOut)
    {
        var ship = Moving with { Energy = new EnergyBar(energy, 100) };

        var volley = Fire(ship, [new WeaponSlot(TestWeapons.Beam, 0, lockedOut)], new WeaponInput(fire, new Vec2(300, 0)));

        Assert.Equal(expectedBeams, volley.Beams.Count);
        Assert.Equal(expectedLockedOut, volley.Armament.Slots[0].LockedOut);
        Assert.Equal(expectedBeams == 0 ? energy : energy - 2, volley.Ship.Energy.Amount, 9);
    }

    [Fact]
    public void A_wide_beam_fires_its_strip_with_its_own_loop()
    {
        var volley = Fire(Moving, [new WeaponSlot(TestWeapons.WideBeam, 0)], new WeaponInput(true, new Vec2(0, -300)));

        Assert.Equal(new BeamShot(new Segment(Vec2.Zero, new Vec2(0, -500)), 1, 40, "wide"), Assert.Single(volley.Beams));
        Assert.Empty(volley.Fired);
    }

    [Fact]
    public void A_pulse_beam_fires_a_pulse_of_its_whole_damage_pays_per_pulse_reloads_and_sounds_as_a_shot()
    {
        var volley = Fire(Moving, [new WeaponSlot(TestWeapons.PulseBeam, 0)], new WeaponInput(true, new Vec2(0, -300)));

        var pulse = Assert.Single(volley.Beams);
        Assert.Equal(new BeamShot(new Segment(Vec2.Zero, new Vec2(0, -500)), 6, 0, null), pulse);
        Assert.True(pulse.IsPulse);
        Assert.Equal(90, volley.Ship.Energy.Amount, 9);
        Assert.Equal(1, volley.Armament.Slots[0].ReloadLeft);
        Assert.Equal(new FiredShot(Vec2.Zero, new Vec2(0, -1), WeaponKind.Beam, null, 6, 1, "pulse"), Assert.Single(volley.Fired));
    }

    [Theory]
    [InlineData(0.3, 100, 0)]
    [InlineData(0, 9.9, 0)]
    [InlineData(0, 10, 1)]
    public void A_pulse_beam_waits_for_its_reload_and_the_energy_and_never_goes_out(double reloadLeft, double energy, int expectedPulses)
    {
        var ship = Moving with { Energy = new EnergyBar(energy, 100) };

        var volley = Fire(ship, [new WeaponSlot(TestWeapons.PulseBeam, reloadLeft)], new WeaponInput(true, new Vec2(300, 0)));

        Assert.Equal(expectedPulses, volley.Beams.Count);
        Assert.False(volley.Armament.Slots[0].LockedOut);
    }

    [Fact]
    public void A_missile_leaves_toward_the_aim_at_its_own_speed_locked_on_the_drone_nearest_the_aim()
    {
        var volley = Fire(Moving, [new WeaponSlot(TestWeapons.Missile, 0)], new WeaponInput(true, new Vec2(300, 0)));

        var missile = Assert.Single(volley.Missiles);
        Assert.Equal(new Missile(Vec2.Zero, 0, 1, 0, TestWeapons.Missile.Missile!), missile);
        Assert.Equal(new Vec2(500, 0), missile.Velocity);
        Assert.Equal(90, volley.Ship.Energy.Amount);
        Assert.Equal(1, volley.Armament.Slots[0].ReloadLeft);
    }

    [Theory]
    [InlineData(false, 0, 100, 0)]
    [InlineData(true, 0.5, 100, 0)]
    [InlineData(true, 0, 9.9, 0)]
    [InlineData(true, 0, 10, 1)]
    public void A_missile_needs_the_button_a_loaded_launcher_and_the_energy(bool fire, double reloadLeft, double energy, int expectedMissiles)
    {
        var ship = Moving with { Energy = new EnergyBar(energy, 100) };

        var volley = Fire(ship, [new WeaponSlot(TestWeapons.Missile, reloadLeft)], new WeaponInput(fire, new Vec2(300, 0)));

        Assert.Equal(expectedMissiles, volley.Missiles.Count);
        Assert.Equal(expectedMissiles == 0 ? energy : energy - 10, volley.Ship.Energy.Amount, 9);
    }

    [Fact]
    public void A_missile_with_no_drone_near_the_aim_has_no_lock()
    {
        var volley = Fire(Moving, [new WeaponSlot(TestWeapons.Missile, 0)], new WeaponInput(true, new Vec2(0, 300)));

        Assert.Null(Assert.Single(volley.Missiles).Target);
    }

    [Theory]
    [InlineData(2, 300, -100, new[] { 1 })]
    [InlineData(3, 300, -100, new[] { 1 })]
    [InlineData(2, 0, 300, new int[0])]
    [InlineData(1, 300, -100, new int[0])]
    [InlineData(4, 300, -40, new[] { 0, 1 })]
    [InlineData(6, 300, -40, new[] { 0, 1 })]
    [InlineData(6, 300, -100, new[] { 1, 0 })]
    public void The_lock_preview_names_the_drones_the_missiles_from_the_active_slots_would_lock(int activeMask, double aimX, double aimY, int[] expected)
    {
        var armament = new Armament([.. CannonAndMissile(), new WeaponSlot(TestWeapons.Swarm, 0)], new ActiveSlots(activeMask));

        Assert.Equal(expected, Gunnery.LockPreview(armament, Drones, new Vec2(aimX, aimY)));
    }

    [Fact]
    public void A_swarm_launches_its_missiles_in_a_fan_each_locking_the_drone_on_its_side_for_the_price_of_one_launch()
    {
        var volley = Fire(Moving, [new WeaponSlot(TestWeapons.Swarm, 0)], new WeaponInput(true, new Vec2(300, -40)));

        var aim = new Vec2(300, -40).Angle;
        double[] expectedHeadings = [aim - 0.3, aim, aim + 0.3];
        Assert.Equal(3, volley.Missiles.Count);
        for (var index = 0; index < expectedHeadings.Length; index++)
        {
            Assert.Equal(expectedHeadings[index], volley.Missiles[index].Heading, 9);
            Assert.Equal(Vec2.Zero, volley.Missiles[index].Position);
        }

        Assert.Equal([1, 1, 0], volley.Missiles.Select(missile => missile.Target));
        var fired = Assert.Single(volley.Fired);
        Assert.Equal(WeaponKind.Missile, fired.Kind);
        Assert.Equal(24, fired.Damage, 9);
        Assert.Equal(3, fired.Pellets);
        Assert.Equal("swarm", fired.Sound);
        Assert.Equal(90, volley.Ship.Energy.Amount);
        Assert.Equal(1, volley.Armament.Slots[0].ReloadLeft);
    }

    [Fact]
    public void Each_round_and_missile_is_reported_fired_along_the_aim_without_the_ships_velocity_and_a_beam_is_not()
    {
        IReadOnlyList<WeaponSlot> slots = [.. CannonAndMissile(), new WeaponSlot(TestWeapons.Beam, 0)];

        var volley = Fire(Moving, slots, new WeaponInput(true, new Vec2(0, 300)), activeMask: 7);

        FiredShot[] expected =
        [
            new(Vec2.Zero, new Vec2(0, 1), WeaponKind.Cannon, null, 5),
            new(Vec2.Zero, new Vec2(0, 1), WeaponKind.Missile, null, 8),
        ];
        Assert.Equal(expected, volley.Fired);
        Assert.Single(volley.Beams);
    }

    [Fact]
    public void A_scatter_shot_fires_its_pellets_in_an_even_fan_around_the_aim_for_the_price_of_one_shot()
    {
        var volley = Fire(Moving, [new WeaponSlot(TestWeapons.Scatter, 0)], new WeaponInput(true, new Vec2(0, 300)));

        double[] expectedAngles = [(Math.PI / 2) - 0.2, Math.PI / 2, (Math.PI / 2) + 0.2];
        Assert.Equal(3, volley.Rounds.Count);
        for (var index = 0; index < expectedAngles.Length; index++)
        {
            var round = volley.Rounds[index];
            var own = round.Velocity - Moving.Motion.Velocity;
            Assert.Equal(expectedAngles[index], own.Angle, 9);
            Assert.Equal(1000, own.Length, 9);
            Assert.Equal(new Round(Vec2.Zero, round.Velocity, 0.5, 5), round);
        }

        Assert.Equal(new FiredShot(Vec2.Zero, new Vec2(0, 1), WeaponKind.Cannon, null, 15, 3), Assert.Single(volley.Fired));
        Assert.Equal(90, volley.Ship.Energy.Amount);
        Assert.Equal(0.5, volley.Armament.Slots[0].ReloadLeft);
    }

    [Theory]
    [InlineData(1, 0.4)]
    [InlineData(4, 0)]
    public void A_cannon_of_one_pellet_or_no_spread_fires_every_round_along_the_aim(int pellets, double spread)
    {
        var cannon = TestWeapons.Cannon.Cannon! with { Pellets = pellets, Spread = spread };

        var directions = cannon.Directions(new Vec2(0, 1));

        Assert.Equal(pellets, directions.Count);
        Assert.All(directions, direction => Assert.Equal(Math.PI / 2, direction.Angle, 9));
    }

    [Fact]
    public void Nothing_is_reported_fired_when_the_bar_cannot_pay()
    {
        var ship = Moving with { Energy = new EnergyBar(5, 100) };

        var volley = Fire(ship, CannonAndMissile(), new WeaponInput(true, new Vec2(300, 0)), activeMask: 3);

        Assert.Empty(volley.Fired);
    }

    [Fact]
    public void Combined_fire_shoots_every_active_slot_and_pays_their_sum_times_the_factor()
    {
        var volley = Fire(Moving, CannonAndMissile(), new WeaponInput(true, new Vec2(300, 0)), activeMask: 3);

        Assert.Single(volley.Rounds);
        Assert.Single(volley.Missiles);
        Assert.Equal(70, volley.Ship.Energy.Amount, 9);
        Assert.Equal([0.5, 1.0], volley.Armament.Slots.Select(slot => slot.ReloadLeft));
    }

    [Theory]
    [InlineData(1, 0, 100, 1, 0, 90)]
    [InlineData(2, 0, 100, 0, 1, 90)]
    [InlineData(3, 0, 100, 1, 1, 70)]
    [InlineData(3, 0.3, 100, 0, 1, 85)]
    [InlineData(3, 0, 30, 1, 1, 0)]
    [InlineData(3, 0, 29.9, 0, 0, 29.9)]
    [InlineData(3, 0.3, 14.9, 0, 0, 14.9)]
    public void While_combined_every_shot_costs_the_factor_and_without_the_whole_sum_nothing_fires(
        int activeMask, double cannonReloadLeft, double energy, int expectedRounds, int expectedMissiles, double expectedEnergy)
    {
        var ship = Moving with { Energy = new EnergyBar(energy, 100) };

        var volley = Fire(ship, CannonAndMissile(cannonReloadLeft), new WeaponInput(true, new Vec2(300, 0)), activeMask);

        Assert.Equal(expectedRounds, volley.Rounds.Count);
        Assert.Equal(expectedMissiles, volley.Missiles.Count);
        Assert.Equal(expectedEnergy, volley.Ship.Energy.Amount, 9);
    }

    [Fact]
    public void A_combined_beam_that_the_bar_cannot_pay_goes_out_and_the_cannon_fires_on_alone()
    {
        // Beam 2 per step plus a cannon shot of 10, times 1.5: 18 is more than the 17 in the bar.
        var ship = Moving with { Energy = new EnergyBar(17, 100) };
        var aim = new WeaponInput(true, new Vec2(300, 0));
        var dry = Fire(ship, [new WeaponSlot(TestWeapons.Beam, 0), new WeaponSlot(TestWeapons.Cannon, 0)], aim, activeMask: 3);

        var next = Fire(dry.Ship, dry.Armament.Slots, aim, activeMask: 3);

        Assert.Empty(dry.Beams);
        Assert.Empty(dry.Rounds);
        Assert.True(dry.Armament.Slots[0].LockedOut);
        Assert.Empty(next.Beams);
        Assert.Single(next.Rounds);
        Assert.Equal(2, next.Ship.Energy.Amount, 9);
    }

    [Fact]
    public void A_mine_layer_lays_a_still_mine_at_its_pod_and_pays_for_it_as_a_shot()
    {
        IReadOnlyList<WeaponSlot> slots =
        [
            new WeaponSlot(TestWeapons.Cannon, 0),
            new WeaponSlot(TestWeapons.MineLayer, 0) { Hardpoint = new Hardpoint(new Vec2(-10, 0), MountKind.Turret) },
        ];

        var volley = Fire(Moving, slots, new WeaponInput(true, new Vec2(0, 300)), activeMask: 2);

        Assert.Equal(new Mine(new Vec2(-10, 0), 0, 1, TestWeapons.MineLayer.Mine!), Assert.Single(volley.Mines));
        var laid = Assert.Single(volley.Fired);
        Assert.Equal(WeaponKind.Mine, laid.Kind);
        Assert.Equal(new Vec2(-10, 0), laid.Position);
        Assert.Equal(90, volley.Ship.Energy.Amount);
        Assert.Equal(0.5, volley.Armament.Slots[1].ReloadLeft);
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(1, 0, 1)]
    [InlineData(2, 0, 0)]
    [InlineData(0, 2, 1)]
    public void A_mine_layer_lays_no_mine_and_pays_nothing_while_its_cap_of_its_own_mines_is_out(int ownOut, int otherSlotOut, int expectedMines)
    {
        IReadOnlyList<WeaponSlot> slots = [new WeaponSlot(TestWeapons.MineLayer, 0), new WeaponSlot(TestWeapons.MineLayer, 0)];
        var mine = new Mine(new Vec2(50, 50), 0.2, 0, TestWeapons.MineLayer.Mine!);
        IReadOnlyList<Mine> mines = [.. Enumerable.Repeat(mine, ownOut), .. Enumerable.Repeat(mine with { Slot = 1 }, otherSlotOut)];

        var volley = Gunnery.Fire(Moving, new Armament(slots, ActiveSlots.First), Drones, new WeaponInput(true, new Vec2(300, 0)), CombinedFireFactor, Step, mines);

        Assert.Equal(expectedMines, volley.Mines.Count);
        Assert.Equal(100 - (10 * expectedMines), volley.Ship.Energy.Amount);
        Assert.Equal(expectedMines == 0, Gunnery.IsCapped(slots[0], 0, mines));
    }

    /// <summary>A shell gun in slot 1 and, when combined, a cannon in slot 2; the ship flies east at 100 px/s.</summary>
    private static Volley FireShellGun(bool fire, bool heldBefore, double reloadLeft = 0, int? shellOutOfSlot = null, int activeMask = 1, double energy = 100)
    {
        IReadOnlyList<WeaponSlot> slots = [new WeaponSlot(TestWeapons.ShellGun, reloadLeft), new WeaponSlot(TestWeapons.Cannon, 0)];
        var armament = new Armament(slots, new ActiveSlots(activeMask)) { FireHeld = heldBefore };
        IReadOnlyList<Shell> shells = shellOutOfSlot is { } slot ? [new Shell(new Vec2(0, 200), new Vec2(0, 500), 0.4, slot, TestWeapons.ShellGun.Shell!)] : [];
        var ship = Moving with { Energy = new EnergyBar(energy, 100) };
        return Gunnery.Fire(ship, armament, Drones, new WeaponInput(fire, new Vec2(0, 300)), CombinedFireFactor, Step, shells: shells);
    }

    [Fact]
    public void A_press_fires_a_shell_straight_at_the_aim_without_the_ships_velocity()
    {
        var volley = FireShellGun(fire: true, heldBefore: false);

        Assert.Equal(new Shell(Vec2.Zero, new Vec2(0, 500), 0, 0, TestWeapons.ShellGun.Shell!), Assert.Single(volley.Shells));
        Assert.Equal(new FiredShot(Vec2.Zero, new Vec2(0, 1), WeaponKind.Shell, null, 8), Assert.Single(volley.Fired));
        Assert.Equal(90, volley.Ship.Energy.Amount);
        Assert.Equal(1, volley.Armament.Slots[0].ReloadLeft);
        Assert.True(volley.Armament.FireHeld);
        Assert.Empty(volley.Detonated);
    }

    [Theory]
    [InlineData(true, false, 0.0, null, 100, 1, 0)]
    [InlineData(true, true, 0.0, null, 100, 0, 0)]
    [InlineData(false, false, 0.0, null, 100, 0, 0)]
    [InlineData(true, false, 0.5, null, 100, 0, 0)]
    [InlineData(true, false, 0.0, null, 9, 0, 0)]
    [InlineData(true, false, 0.5, 0, 100, 0, 1)]
    [InlineData(true, false, 0.0, 0, 100, 0, 1)]
    [InlineData(true, false, 0.5, 0, 0, 0, 1)]
    [InlineData(true, true, 0.0, 0, 100, 0, 0)]
    [InlineData(false, true, 0.0, 0, 100, 0, 0)]
    [InlineData(true, false, 0.0, 1, 100, 1, 0)]
    public void A_shell_gun_acts_on_a_press_alone_and_detonates_instead_of_firing_while_its_shell_is_out(bool fire, bool heldBefore, double reloadLeft, int? shellOutOfSlot, double energy, int expectedShells, int expectedDetonated)
    {
        var volley = FireShellGun(fire, heldBefore, reloadLeft, shellOutOfSlot, energy: energy);

        Assert.Equal(expectedShells, volley.Shells.Count);
        Assert.Equal(expectedDetonated, volley.Detonated.Count);
        Assert.Equal(energy - (10 * expectedShells), volley.Ship.Energy.Amount);
    }

    [Theory]
    [InlineData(2, 0, 1)]
    [InlineData(3, 1, 1)]
    public void A_press_detonates_only_while_the_shells_slot_is_active_and_other_slots_fire_on(int activeMask, int expectedDetonated, int expectedRounds)
    {
        var volley = FireShellGun(fire: true, heldBefore: false, shellOutOfSlot: 0, activeMask: activeMask);

        Assert.Equal(expectedDetonated, volley.Detonated.Count);
        Assert.Equal(expectedRounds, volley.Rounds.Count);
        Assert.Empty(volley.Shells);
    }

    [Fact]
    public void Each_slot_fires_from_its_pod_a_turret_toward_the_aim_and_a_fixed_mount_along_the_nose()
    {
        IReadOnlyList<WeaponSlot> slots =
        [
            new WeaponSlot(TestWeapons.Cannon, 0) { Hardpoint = new Hardpoint(new Vec2(0, -10), MountKind.Turret) },
            new WeaponSlot(TestWeapons.Missile, 0) { Hardpoint = new Hardpoint(new Vec2(0, 10), MountKind.Turret) },
            new WeaponSlot(TestWeapons.Beam, 0) { Hardpoint = new Hardpoint(new Vec2(10, 0), MountKind.Fixed) },
        ];

        var volley = Fire(Moving, slots, new WeaponInput(true, new Vec2(0, 300)), activeMask: 7);

        Assert.Equal(new Round(new Vec2(0, -10), new Vec2(100, 1000), 0.5, 5), Assert.Single(volley.Rounds));
        var missile = Assert.Single(volley.Missiles);
        Assert.Equal(new Vec2(0, 10), missile.Position);
        Assert.Equal(Math.PI / 2, missile.Heading, 9);
        Assert.Equal(new Segment(new Vec2(10, 0), new Vec2(510, 0)), Assert.Single(volley.Beams).Ray);
        Assert.Equal([new Vec2(0, -10), new Vec2(0, 10)], volley.Fired.Select(shot => shot.Position));
    }
}
