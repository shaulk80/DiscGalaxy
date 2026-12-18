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
        return Fight.Start(Parameters, [TestWeapons.Cannon, TestWeapons.Cannon], TestArenas.Targets(Arena));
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
        Assert.Equal([20.0, 20.0], fight.Targets.Select(drone => drone.Hull));
        Assert.Empty(fight.Rounds);
        Assert.Empty(fight.Missiles);
        Assert.Equal(Parameters.Energy.Capacity, fight.Ship.Energy.Amount);
    }

    [Fact]
    public void Combined_fire_set_by_the_keys_stays_and_pays_the_ships_factor()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon, TestWeapons.Missile], TestArenas.Targets(Arena)).SelectSlot(1).ToggleSlot(0);

        var fired = fight.Step(ShipInput.None, new WeaponInput(true, new Vec2(400, 0)), Parameters, Arena, Step).Fight;

        Assert.Equal(new ActiveSlots(3), fired.Armament.Active);
        Assert.Single(fired.Rounds);
        Assert.Single(fired.Missiles);
        Assert.Equal(70, fired.Ship.Energy.Amount, 9);
    }

    [Fact]
    public void Holding_missiles_on_a_still_drone_breaks_it_with_one_blast_per_reload()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Missile, TestWeapons.Cannon], TestArenas.Targets(Arena));
        var hits = new List<ShotHit>();

        // Launches at 0, 1 and 2 s; each flies 390 px at 500 px/s, so the third blast lands at about 2.8 s.
        var broken = Run(fight, new WeaponInput(true, new Vec2(400, 0)), 2.9, hits);

        Assert.True(broken.Targets[0].IsBroken);
        Assert.Equal(3, hits.Count(hit => hit.TargetIndex == 0));
        Assert.Single(hits, hit => hit.BrokeTarget);
        Assert.Equal(20, broken.Targets[1].Hull);
    }

    [Fact]
    public void A_mine_laid_under_the_ship_blows_up_when_its_time_runs_out_and_never_hurts_the_ship()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.MineLayer], TestArenas.Targets(Arena));
        var laid = fight.Step(ShipInput.None, new WeaponInput(true, new Vec2(400, 0)), Parameters, Arena, Step).Fight;
        var blasts = new List<Blast>();
        var shipHits = 0;
        for (var step = 0; step < 150 && blasts.Count == 0; step++)
        {
            var next = laid.Step(ShipInput.None, WeaponInput.None, Parameters, Arena, Step);
            blasts.AddRange(next.Blasts);
            shipHits += next.ShipHits.Count;
            laid = next.Fight;
        }

        // Laid at the slot's pod, 4 px north of the ship's center, it lies there for its 2 s with no drone near, then
        // blows up around the still ship.
        var blast = Assert.Single(blasts);
        Assert.Equal(new Vec2(0, -4), blast.Center);
        Assert.Empty(laid.Mines);
        Assert.Equal(0, shipHits);
        Assert.Equal(Parameters.HullPoints, laid.Ship.Hull);
        Assert.Equal([20.0, 20.0], laid.Targets.Select(drone => drone.Hull));
    }

    [Fact]
    public void A_mine_out_lies_in_the_fight_and_holding_fire_lays_no_more_than_the_cap()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.MineLayer], TestArenas.Targets(Arena));

        var held = Run(fight, new WeaponInput(true, new Vec2(400, 0)), 1.5);

        Assert.Equal(2, held.Mines.Count);
        Assert.All(held.Mines, mine => Assert.Equal(new Vec2(0, -4), mine.Position));
    }

    [Fact]
    public void A_shell_fired_by_one_press_flies_on_while_the_button_is_held_and_explodes_at_the_next()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.ShellGun], TestArenas.Targets(Arena));
        var fire = new WeaponInput(true, new Vec2(0, 400));

        var held = Run(fight, fire, 0.5);
        var released = held.Step(ShipInput.None, WeaponInput.None, Parameters, Arena, Step).Fight;
        var detonated = released.Step(ShipInput.None, fire, Parameters, Arena, Step);

        var shell = Assert.Single(released.Shells);
        Assert.True(shell.IsArmed);
        Assert.Equal(new Blast(shell.Position, 50), Assert.Single(detonated.Blasts));
        Assert.Empty(detonated.Fight.Shells);
        Assert.Empty(detonated.Fired);
    }

    [Fact]
    public void A_locked_missile_turns_after_a_patrolling_drone_it_was_not_aimed_straight_at()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Missile, TestWeapons.Cannon], TestArenas.Targets(Arena));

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
        Assert.Equal(12, launched.Targets[1].Hull);
        Assert.Equal(20, launched.Targets[0].Hull);
    }

    [Fact]
    public void Holding_fire_on_a_still_drone_breaks_it_with_one_round_per_reload()
    {
        var hits = new List<ShotHit>();

        var fight = Run(Start(), new WeaponInput(true, new Vec2(400, 0)), 2, hits);

        Assert.True(fight.Targets[0].IsBroken);
        Assert.Equal(4, hits.Count(hit => hit.TargetIndex == 0));
        Assert.Single(hits, hit => hit.BrokeTarget);
        Assert.False(fight.Targets[1].IsBroken);
    }

    [Fact]
    public void Holding_the_beam_on_a_still_drone_burns_it_at_its_damage_per_second_and_ends_the_beam_at_the_drone_from_its_pod()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Beam, TestWeapons.Cannon], TestArenas.Targets(Arena));
        var aim = new WeaponInput(true, new Vec2(400, 0));
        var last = fight.Step(ShipInput.None, aim, Parameters, Arena, Step);

        for (var step = 1; step < 60; step++)
        {
            last = last.Fight.Step(ShipInput.None, aim, Parameters, Arena, Step);
        }

        Assert.Equal(10, last.Fight.Targets[0].Hull, 6);
        // The beam leaves the first slot's pod and stops on the drone's rim.
        var beam = Assert.Single(last.Beams);
        Assert.True(beam.Stopped);
        Assert.Equal(new Vec2(0, -4), beam.Ray.From);
        Assert.Equal(10, (beam.Ray.To - new Vec2(400, 0)).Length, 6);
        Assert.Equal(HitTarget.Target, Assert.Single(last.Hits).Target);
        Assert.Empty(last.Fight.Rounds);
    }

    [Fact]
    public void A_held_beam_cues_its_start_once_and_its_stop_when_the_button_is_released()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Beam, TestWeapons.Cannon], TestArenas.Targets(Arena));
        var held = new WeaponInput(true, new Vec2(400, 0));
        WeaponInput[] inputs = [held, held, held, WeaponInput.None, WeaponInput.None];
        var cues = new List<FightCue>();

        foreach (var input in inputs)
        {
            var next = fight.Step(ShipInput.None, input, Parameters, Arena, Step);
            cues.AddRange(next.Cues);
            fight = next.Fight;
        }

        Assert.Equal([CueKind.BeamStart, CueKind.BeamStop], cues.Select(cue => cue.Kind));
        Assert.All(cues, cue => Assert.Null(cue.Source));
    }

    [Fact]
    public void Two_held_beams_with_their_own_loops_cue_each_loop_and_a_pulse_beam_cues_none()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Beam, TestWeapons.WideBeam, TestWeapons.PulseBeam], TestArenas.Targets(Arena)).ToggleSlot(1).ToggleSlot(2);
        var held = new WeaponInput(true, new Vec2(400, 0));

        var started = fight.Step(ShipInput.None, held, Parameters, Arena, Step);
        var released = started.Fight.Step(ShipInput.None, WeaponInput.None, Parameters, Arena, Step);

        Assert.Equal(["BeamStart beam", "BeamStart wide"], started.Cues.Select(cue => $"{cue.Kind} {cue.Sound}"));
        Assert.Equal(["beam", "wide"], started.Fight.BeamLoops);
        Assert.Equal(3, started.Beams.Count);
        Assert.Equal("pulse", Assert.Single(started.Fired).Sound);
        Assert.Equal(["BeamStop beam", "BeamStop wide"], released.Cues.Select(cue => $"{cue.Kind} {cue.Sound}"));
    }

    [Fact]
    public void A_held_afterburner_cues_its_start_once_and_its_stop_when_the_key_is_released()
    {
        var fight = Start();
        var held = ShipInput.None with { Afterburner = true };
        ShipInput[] inputs = [held, held, held, ShipInput.None, ShipInput.None];
        var cues = new List<FightCue>();

        foreach (var input in inputs)
        {
            var next = fight.Step(input, WeaponInput.None, Parameters, Arena, Step);
            cues.AddRange(next.Cues);
            fight = next.Fight;
        }

        Assert.Equal([CueKind.AfterburnerStart, CueKind.AfterburnerStop], cues.Select(cue => cue.Kind));
    }

    [Fact]
    public void A_beam_that_wins_the_fight_stops_in_the_winning_step()
    {
        // The beam takes 1/6 of a hull point a step from the only drone, which has 0.3 left: it breaks in the second step.
        var arena = TestArenas.Open with { Drones = [new DronePlacement(400, 0, 10, 0.3)] };
        var fight = Fight.Start(Parameters, [TestWeapons.Beam], TestArenas.Targets(arena));
        var held = new WeaponInput(true, new Vec2(400, 0));

        var started = fight.Step(ShipInput.None, held, Parameters, arena, Step);
        var won = started.Fight.Step(ShipInput.None, held, Parameters, arena, Step);

        Assert.Equal(CueKind.BeamStart, Assert.Single(started.Cues).Kind);
        Assert.Equal(FightOutcome.Won, won.Fight.Outcome);
        Assert.Equal(CueKind.BeamStop, Assert.Single(won.Cues).Kind);
        Assert.Empty(won.Fight.BeamLoops);
    }

    [Fact]
    public void A_turret_cues_its_wind_up_where_it_stands_then_its_burst()
    {
        var arena = TestArenas.Open with { Drones = [new DronePlacement(200, 0, 10, 50, Gun: TestGuns.Gun)] };
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], TestArenas.Targets(arena));
        var cues = new List<FightCue>();

        for (var step = 0; step < 90; step++)
        {
            var next = fight.Step(ShipInput.None, WeaponInput.None, Parameters, arena, Step);
            cues.AddRange(next.Cues);
            fight = next.Fight;
        }

        Assert.Equal([CueKind.WindUp, CueKind.Burst], cues.Select(cue => cue.Kind));
        Assert.All(cues, cue => Assert.Equal(new FightCue(cue.Kind, new Vec2(200, 0), 0), cue));
    }

    [Fact]
    public void Drones_follow_their_patrols_with_the_fight_time()
    {
        var fight = Run(Start(), WeaponInput.None, 1);

        Assert.Equal(1, fight.Seconds, 6);
        Assert.Equal(new Vec2(400, 0), fight.Targets[0].Position);
        Assert.Equal(-400, fight.Targets[1].Position.Y, 6);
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
            var drone = fight.Targets[0];
            Assert.False(hull.Contains(drone.Position), $"Step {step}");
            Assert.True((hull.NearestPoint(drone.Position) - drone.Position).Length >= drone.Shape.Radius - 1e-6, $"Step {step}");
        }

        Assert.True(((Drone)fight.Targets[0]).Offset.X > 0, $"{((Drone)fight.Targets[0]).Offset}");
        Assert.True(fight.Ship.Motion.Position.X > 300, $"{fight.Ship.Motion.Position}");
    }

    [Theory]
    [InlineData(100.0, false, false, null)]
    [InlineData(100.0, true, false, null)]
    [InlineData(100.0, true, true, FightOutcome.Won)]
    [InlineData(0.0, false, false, FightOutcome.Lost)]
    [InlineData(0.0, true, true, FightOutcome.Lost)]
    public void The_fight_is_lost_when_the_hull_is_gone_and_won_when_every_drone_is_broken(
        double hull, bool firstBroken, bool secondBroken, FightOutcome? expected)
    {
        var fight = Start();
        bool[] broken = [firstBroken, secondBroken];
        var decided = fight with
        {
            Ship = fight.Ship with { Hull = hull },
            Targets = [.. fight.Targets.Select((drone, index) => broken[index] ? drone.Damaged(drone.Hull) : drone)],
        };

        Assert.Equal(expected, decided.Outcome);
    }

    [Fact]
    public void A_fight_without_drones_is_never_won()
    {
        var empty = Fight.Start(Parameters, [TestWeapons.Cannon, TestWeapons.Cannon], TestArenas.Targets(TestArenas.Open));

        Assert.Null(empty.Outcome);
    }

    [Fact]
    public void A_decided_fight_stands_still()
    {
        var lost = Start() with { Ship = Start().Ship with { Hull = 0 } };

        var step = lost.Step(ShipInput.None with { Thrust = 1 }, new WeaponInput(true, new Vec2(400, 0)), Parameters, Arena, Step);

        Assert.Same(lost, step.Fight);
        Assert.Empty(step.Hits);
    }

    [Fact]
    public void A_paused_fight_stands_still_while_the_keys_are_held()
    {
        var moving = Run(Start(), new WeaponInput(true, new Vec2(400, 0)), 0.5);
        var paused = moving.TogglePause();
        var held = ShipInput.None with { Thrust = 1, Afterburner = true, Shield = true };

        var step = paused.Step(held, new WeaponInput(true, new Vec2(400, 0)), Parameters, Arena, Step);

        Assert.True(paused.Paused);
        Assert.Same(paused, step.Fight);
        Assert.Empty(step.Hits);
    }

    [Fact]
    public void The_slot_keys_change_the_active_weapons_during_the_pause()
    {
        var paused = Start().TogglePause();

        var changed = paused.SelectSlot(1).ToggleSlot(0);

        Assert.True(changed.Paused);
        Assert.Equal(new ActiveSlots(3), changed.Armament.Active);
    }

    [Fact]
    public void Ending_the_pause_lets_the_fight_go_on_where_it_stood()
    {
        var paused = Run(Start(), WeaponInput.None, 0.5).TogglePause();

        var resumed = Run(paused.TogglePause(), WeaponInput.None, 0.5);

        Assert.False(resumed.Paused);
        Assert.Equal(1.0, resumed.Seconds, 9);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_decided_fight_cannot_be_paused_but_a_pause_can_always_end(bool pausedBefore)
    {
        var fight = pausedBefore ? Start().TogglePause() : Start();
        var lost = fight with { Ship = fight.Ship with { Hull = 0 } };

        var toggled = lost.TogglePause();

        Assert.False(toggled.Paused);
    }

    [Theory]
    [InlineData(false, 90.0)]
    [InlineData(true, 100.0)]
    public void A_turret_winds_up_and_hits_the_ship_unless_the_shield_is_raised(bool shield, double expectedHull)
    {
        // The turret 200 px east winds up for 1 s, then its round flies 190 px at 500 px/s to the hull.
        var arena = TestArenas.Open with { Drones = [new DronePlacement(200, 0, 10, 50, Gun: TestGuns.Gun)] };
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon, TestWeapons.Cannon], TestArenas.Targets(arena));
        var hits = new List<ShipHit>();

        for (var step = 0; step < 90; step++)
        {
            var next = fight.Step(ShipInput.None with { Shield = shield }, WeaponInput.None, Parameters, arena, Step);
            hits.AddRange(next.ShipHits);
            fight = next.Fight;
        }

        Assert.Equal(expectedHull, fight.Ship.Hull, 6);
        Assert.Equal(shield, Assert.Single(hits).IsShielded);
        Assert.True(((Drone)fight.Targets[0]).Gun.Cooldown > 0);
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
