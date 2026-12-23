using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The ship's weapons against missiles of the <see cref="TestEnemies.Rockets"/> and mines of the
/// <see cref="TestEnemies.Mines"/> (both 5 hull points within 8 px) in whole fight steps (decisions 0047 and 0056). The ship is at the origin; a drone far off, target 0, keeps the fight going.
/// </summary>
public class MissileScreenTests
{
    private const double Step = 0.1;

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static readonly ITarget FarDrone = Drone.Start(new DronePlacement(0, 5000, 10, 50));

    private static readonly MissileParameters Warhead = new(1, 0, Damage: 6, BlastRadius: 50, Speed: 100, TurnRate: 0, Range: 1000, LockRadius: 200);

    private static Fight Incoming(params HostileMissile[] missiles)
    {
        return Fight.Start(Parameters, [TestWeapons.Cannon], [FarDrone]) with { HostileMissiles = missiles };
    }

    private static FightStep Stepped(Fight fight)
    {
        return fight.Step(ShipInput.None, WeaponInput.None, Parameters, TestArenas.Open, Step);
    }

    private static Fight Mined(params HostileMine[] mines)
    {
        return Fight.Start(Parameters, [TestWeapons.Cannon], [FarDrone]) with { HostileMines = mines };
    }

    /// <summary>A round flying at the missile or the mine 200 px east: one with its 5 hull points shoots it, a lighter one only damages it.</summary>
    [Theory]
    [InlineData(HitTarget.Missile, 5, 0)]
    [InlineData(HitTarget.Missile, 3, 1)]
    [InlineData(HitTarget.Mine, 5, 0)]
    [InlineData(HitTarget.Mine, 3, 1)]
    public void A_round_shoots_it_down_once_its_hull_is_gone(HitTarget target, double damage, int left)
    {
        var at = new Vec2(200, 0);
        var threatened = target == HitTarget.Mine ? Mined(TestEnemies.MineAt(at)) : Incoming(TestEnemies.MissileAt(at, Math.PI));
        var fight = threatened with { Rounds = [new Round(new Vec2(150, 0), new Vec2(1000, 0), 1, damage)] };

        var step = Stepped(fight);

        var hit = Assert.Single(step.Hits);
        Assert.Equal(target, hit.Target);
        Assert.Null(hit.TargetIndex);
        Assert.Equal(192, hit.Position.X, 6);
        Assert.Empty(step.Fight.Rounds);
        Assert.Equal(left, step.Fight.HostileMissiles.Count + step.Fight.HostileMines.Count);
        Assert.Equal(1 - left, step.ShotDown.Count);
        Assert.Empty(step.Blasts);
        Assert.Equal(50, step.Fight.Targets[0].Hull);
    }

    [Fact]
    public void A_blast_shoots_down_every_missile_and_mine_it_reaches()
    {
        var fight = Incoming(
            TestEnemies.MissileAt(new Vec2(200, 40), Math.PI),
            TestEnemies.MissileAt(new Vec2(200, 90), Math.PI)) with
        {
            HostileMines = [TestEnemies.MineAt(new Vec2(200, -40)), TestEnemies.MineAt(new Vec2(200, -90))],
            Missiles = [new Missile(new Vec2(195, 0), 0, 0.05, null, Warhead)],
        };

        var step = Stepped(fight);

        Assert.Equal(2, step.ShotDown.Count);
        Assert.Single(step.Fight.HostileMissiles);
        Assert.Single(step.Fight.HostileMines);
    }

    [Theory]
    [InlineData(HitTarget.Missile)]
    [InlineData(HitTarget.Mine)]
    public void A_beam_burns_it_down_and_stops_at_it(HitTarget target)
    {
        var at = new Vec2(200, 0);
        var missiles = target == HitTarget.Missile ? new[] { TestEnemies.MissileAt(at, Math.PI) } : [];
        var mines = target == HitTarget.Mine ? new[] { TestEnemies.MineAt(at) } : [];
        var struck = BeamStrike.Resolve(
            [new BeamShot(new Segment(Vec2.Zero, new Vec2(400, 0)), 5)],
            MissileScreen.Behind([Drone.Start(new DronePlacement(300, 0, 10, 50))], missiles, mines),
            TestArenas.Open);

        var screened = MissileScreen.Split(struck.Targets, 1);

        Assert.Single(screened.ShotDown);
        Assert.Equal(50, screened.Targets[0].Hull);
        Assert.Equal(192, struck.Beams[0].Ray.To.X, 6);
    }

    /// <summary>The ship's armed mine goes off as a hostile missile or mine comes near, as it does for any target.</summary>
    [Theory]
    [InlineData(HitTarget.Missile)]
    [InlineData(HitTarget.Mine)]
    public void A_mine_of_the_ship_goes_off_for_it(HitTarget target)
    {
        var at = new Vec2(200, 0);
        var threatened = target == HitTarget.Mine ? Mined(TestEnemies.MineAt(at)) : Incoming(TestEnemies.MissileAt(at, Math.PI));
        var layer = new MineParameters(Reload: 1, EnergyPerShot: 0, Damage: 10, BlastRadius: 60, ArmSeconds: 0.5, TriggerRadius: 30, LifeSeconds: 10, Cap: 3);
        var fight = threatened with { Mines = [new Mine(new Vec2(180, 0), 1, 0, layer)] };

        var step = Stepped(fight);

        Assert.Single(step.ShotDown);
        Assert.Empty(step.Fight.Mines);
    }

    /// <summary>The owner's rule: the ship's missiles lock ships only, however near the mouse a hostile missile or mine is.</summary>
    [Fact]
    public void The_ships_missiles_do_not_lock_on_it()
    {
        var weapon = TestWeapons.Cannon with { Kind = WeaponKind.Missile, Cannon = null, Missile = Warhead };
        var fight = Fight.Start(Parameters, [weapon], [FarDrone]) with
        {
            HostileMissiles = [TestEnemies.MissileAt(new Vec2(200, 0), Math.PI)],
            HostileMines = [TestEnemies.MineAt(new Vec2(200, 20))],
        };

        var step = fight.Step(ShipInput.None, new WeaponInput(true, new Vec2(200, 0)), Parameters, TestArenas.Open, Step);

        Assert.Null(Assert.Single(step.Fight.Missiles).Target);
    }

    [Fact]
    public void A_fight_is_won_with_missiles_in_flight_and_mines_out()
    {
        var broken = Incoming(TestEnemies.MissileAt(new Vec2(200, 0), Math.PI)) with { HostileMines = [TestEnemies.MineAt(new Vec2(200, 0))], Targets = [FarDrone.Damaged(50)] };

        Assert.Equal(FightOutcome.Won, broken.Outcome);
    }

    /// <summary>A launch, a missile shot down and one that hits the ship each ask for their sound.</summary>
    [Fact]
    public void Missiles_sound_as_they_leave_and_burst()
    {
        var due = TestEnemies.BoatAt(new Vec2(300, 0), gun: new GunState(0, 0, 1, 0.05));
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], [due]) with
        {
            HostileMissiles = [TestEnemies.MissileAt(new Vec2(0, 200), Math.PI)],
            Rounds = [new Round(new Vec2(0, 150), new Vec2(0, 1000), 1, 5)],
        };

        var sounds = FightSounds.Of(Stepped(fight), 20);

        Assert.Contains(new SoundCue(FightSounds.Missile, new Vec2(300, 0)), sounds);
        Assert.Contains(new SoundCue(FightSounds.Blast, new Vec2(0, 200)), sounds);
    }
}
