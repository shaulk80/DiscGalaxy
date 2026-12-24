using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// How enemies react to a missile of the ship (decision 0043). The <see cref="TestWeapons.Missile"/> flies 500 px/s for
/// one second; every enemy here notices it 0.4 s after its launch. The ship is still at the origin, nose east, unless
/// a test says otherwise; one step lasts 0.1 s.
/// </summary>
public class MissileReactionTests
{
    private const double Step = 0.1;

    private const double Reaction = 0.4;

    private const double DashSpeed = 150;

    private static readonly EnemyKind Gunship = TestEnemies.Gunship with
    {
        Phases = [new EnemyPhase("stand-off", TestEnemies.Standoff with { MissileReaction = Reaction })],
    };

    private static readonly EnemyKind Fighter = TestEnemies.Fighter with
    {
        Phases =
        [
            .. TestEnemies.Fighter.Phases.Select(phase => phase.Regroup is { } regroup
                ? phase with { Regroup = regroup with { Scatter = new ScatterParameters(Reaction, DashSpeed) } }
                : phase),
        ],
    };

    private static readonly EnemyKind Verger = TestEnemies.Guard with
    {
        Phases = [.. TestEnemies.Guard.Phases.Select(phase => phase with { Throw = phase.Throw! with { MissileReaction = Reaction } })],
    };

    private static Missile MissileAt(double x, double y, int? target, double flown = 0.5)
    {
        var weapon = TestWeapons.Missile.Missile!;
        return new Missile(new Vec2(x, y), Math.PI, weapon.FlightSeconds - flown, target, weapon);
    }

    private static Enemy Moved(IReadOnlyList<ITarget> targets, int self, ShipState ship, params Missile[] missiles)
    {
        return (Enemy)targets[self].Moved(new Surroundings(ship, targets, self, TestArenas.Open, 0) { Missiles = missiles }, Step);
    }

    /// <summary>The gunship at the origin, nose east, the ship 200 px ahead of it, with the gun in the state.</summary>
    private static Enemy GuardedGunship(GunState gun, double missileY, int? target = 0, double flown = 0.5)
    {
        var gunship = TestEnemies.GunshipAtOrigin() with { Kind = Gunship, Gun = gun };
        return Moved([gunship, gunship], 0, ShipAt(200, 0), MissileAt(0, missileY, target, flown));
    }

    /// <summary>The ship stays straight ahead, so every turn (at most 0.05 rad a step) is the missile's doing.</summary>
    [Theory]
    [InlineData(300, 0.05)]
    [InlineData(-300, -0.05)]
    public void A_gunship_turns_its_shield_to_a_missile_locked_on_it(double missileY, double turned)
    {
        var gunship = GuardedGunship(default, missileY);

        Assert.Equal(turned, gunship.Motion.Heading, 9);
        Assert.Null(gunship.Aimed(ShipAt(200, 0), Step).Round);
        Assert.Equal(0, ((Enemy)gunship.Aimed(ShipAt(200, 0), Step).Target).Gun.WindUp);
    }

    /// <summary>A missile too fresh, without a lock, or locked on another gunship is not noticed: the nose stays on the ship and the gun winds up.</summary>
    [Theory]
    [InlineData(0, 0.3)]
    [InlineData(null, 0.5)]
    [InlineData(1, 0.5)]
    public void A_gunship_fights_on_while_no_missile_is_noticed(int? target, double flown)
    {
        var gunship = GuardedGunship(default, 300, target, flown);

        Assert.Equal(0, gunship.Motion.Heading, 9);
        Assert.Equal(Step, ((Enemy)gunship.Aimed(ShipAt(200, 0), Step).Target).Gun.WindUp, 9);
    }

    /// <summary>A reaction never cancels a signal that has started: in a wind-up and between the rounds of a burst the nose stays on the ship.</summary>
    [Theory]
    [InlineData(0.2, 0)]
    [InlineData(0, 1)]
    public void A_gunship_finishes_its_attack_before_it_guards(double windUp, int shotsLeft)
    {
        var gunship = GuardedGunship(new GunState(windUp, 0, shotsLeft, 0.25), 300);

        Assert.Equal(0, gunship.Motion.Heading, 9);
        Assert.False(gunship.Phase.Guarding);
    }

    [Fact]
    public void A_gunship_guards_against_the_nearest_missile()
    {
        var gunship = TestEnemies.GunshipAtOrigin() with { Kind = Gunship };

        var moved = Moved([gunship], 0, ShipAt(200, 0), MissileAt(0, -400, 0), MissileAt(0, 300, 0));

        Assert.Equal(0.05, moved.Motion.Heading, 9);
    }

    /// <summary>
    /// A verger at the origin with its nose on the ship, a missile to its right (decision 0058): it turns to the missile by
    /// its 0.4 rad a step, but only with its branch in its hand, and not when it can throw (within 300 px, cooled down) or
    /// already winds up.
    /// </summary>
    [Theory]
    [InlineData(200, 1, 0, 0.5, 0, false, true)]
    [InlineData(400, 0, 0, 0.5, 0, false, true)]
    [InlineData(200, 1, 0, 0.3, 0, false, false)]
    [InlineData(200, 1, 0, 0.5, null, false, false)]
    [InlineData(200, 1, 0, 0.5, 0, true, false)]
    [InlineData(200, 0, 0, 0.5, 0, false, false)]
    [InlineData(200, 0, 0.2, 0.5, 0, false, false)]
    public void A_verger_turns_the_branch_in_its_hand_to_a_missile(double shipX, double cooldown, double windUp, double flown, int? target, bool isOut, bool guards)
    {
        var verger = new Enemy(Verger, new ShipState(Vec2.Zero, Vec2.Zero, 0), Verger.HullPoints, new GunState(windUp, cooldown));
        HostileBranch[] branches = isOut ? [TestEnemies.GuardBranchAt(new Vec2(100, 0), new Vec2(1, 0))] : [];
        var around = new Surroundings(ShipAt(shipX, 0), [verger], 0, TestArenas.Open, 0) { Missiles = [MissileAt(0, 300, target, flown)], HostileBranches = branches };

        var moved = (Enemy)verger.Moved(around, Step);

        Assert.Equal(guards, moved.Phase.Guarding);
        Assert.Equal(guards ? 0.4 : 0, moved.Motion.Heading, 2);
    }

    /// <summary>
    /// Three gathering fighters, nose east like the ship, and a missile locked on the middle one: the outer two dash off
    /// it to their own sides at 150 px/s (and strafe on at 40 px/s/s), and keep their noses where they were.
    /// </summary>
    [Fact]
    public void A_gathering_swarm_dashes_apart_from_a_missile_locked_on_one_of_it()
    {
        ITarget[] swarm = [Gathering(-40), Gathering(0), Gathering(40)];

        var moved = Enumerable.Range(0, 3).Select(self => Moved(swarm, self, ShipAt(0, 0), MissileAt(-100, 0, 1))).ToList();

        Assert.Equal(-154, moved[0].Velocity.Y, 9);
        Assert.Equal(154, Math.Abs(moved[1].Velocity.Y), 9);
        Assert.Equal(154, moved[2].Velocity.Y, 9);
        Assert.All(moved, fighter => Assert.Equal(0, fighter.Motion.Heading, 9));
    }

    /// <summary>A mate on its way in dashes away from the locked one too, not just to a side of its own nose: 30 px east of it and 40 px south, to the east and south.</summary>
    [Fact]
    public void A_fighter_dashes_straight_away_from_the_locked_one_whatever_its_heading()
    {
        var arriving = Gathering(40);
        ITarget[] swarm = [arriving with { Motion = new ShipState(new Vec2(-370, 40), new Vec2(-100, 0), 2) }, Gathering(0)];

        var moved = Moved(swarm, 0, ShipAt(0, 0), MissileAt(-100, 0, 1));

        Assert.Equal(new Vec2(30, 40).Angle, moved.Phase.Scatter!.Value, 9);
        Assert.Equal(new Vec2(30, 40).Angle, moved.Velocity.Angle, 1);
        Assert.InRange(moved.Velocity.Length, DashSpeed, DashSpeed + 10);
    }

    /// <summary>The locked fighter leaves across the missile's flight: off its mate, or alone to the side it already drifts to.</summary>
    [Theory]
    [InlineData(0, 40.0, -154)]
    [InlineData(0, -40.0, 154)]
    [InlineData(10, null, 154)]
    [InlineData(-10, null, -154)]
    public void The_locked_fighter_dashes_across_the_missiles_flight(double drift, double? mateY, double expected)
    {
        var fighter = Gathering(0);
        var drifting = fighter with { Motion = fighter.Motion with { Velocity = new Vec2(0, drift) } };
        ITarget[] swarm = mateY is { } y ? [drifting, Gathering(y)] : [drifting];

        var moved = Moved(swarm, 0, ShipAt(0, 0), MissileAt(-100, 0, 0));

        Assert.Equal(expected, moved.Velocity.Y, 9);
    }

    /// <summary>A fighter north of the locked one dashes north; one that already scatters to the south goes on south.</summary>
    [Theory]
    [InlineData(null, -154)]
    [InlineData(Math.PI / 2, 154)]
    public void A_fighter_keeps_the_direction_it_scatters_in(double? running, double expected)
    {
        var fighter = Gathering(-40);

        var moved = Moved([fighter with { Phase = fighter.Phase with { Scatter = running } }, Gathering(0)], 0, ShipAt(0, 0), MissileAt(-100, 0, 1));

        Assert.Equal(expected, moved.Velocity.Y, 9);
    }

    [Fact]
    public void A_scattering_fighter_gathers_again_once_the_missile_is_gone()
    {
        var fighter = Gathering(-40);

        var moved = Moved([fighter with { Phase = fighter.Phase with { Scatter = -Math.PI / 2 } }], 0, ShipAt(0, 0));

        Assert.Null(moved.Phase.Scatter);
        Assert.True(Math.Abs(moved.Velocity.Y) < 10, $"It moves sideways at {moved.Velocity.Y} px/s.");
    }

    /// <summary>A missile too fresh, without a lock, or locked on an enemy of another kind leaves the swarm gathering.</summary>
    [Theory]
    [InlineData(0, 0.3)]
    [InlineData(null, 0.5)]
    [InlineData(2, 0.5)]
    public void A_swarm_gathers_on_while_no_missile_is_noticed(int? target, double flown)
    {
        ITarget[] targets = [Gathering(-45), Gathering(45), TestEnemies.GunshipAtOrigin()];

        var moved = Moved(targets, 0, ShipAt(0, 0), MissileAt(-100, 0, target, flown));

        Assert.NotNull(moved.CurrentPhase.Regroup);
        Assert.True(Math.Abs(moved.Velocity.Y) < 10, $"It moves sideways at {moved.Velocity.Y} px/s.");
    }

    /// <summary>Only the gathering scatters: a fighter in its run-in flies on at the ship.</summary>
    [Fact]
    public void A_fighter_in_its_run_in_does_not_scatter()
    {
        var fighter = TestEnemies.At(new Vec2(-300, 0), 0) with { Kind = Fighter };

        var moved = Moved([fighter], 0, ShipAt(0, 0), MissileAt(-100, 0, 0));

        Assert.Equal(0, moved.Velocity.Y, 9);
        Assert.True(moved.Velocity.X > 0);
    }

    /// <summary>The wait goes on while it scatters, so one missile after another cannot hold a swarm back: after 4 s it leaves for its flank.</summary>
    [Fact]
    public void A_scattering_swarm_still_leaves_when_its_wait_is_over()
    {
        var fighter = TestEnemies.At(new Vec2(500, 0), 0, phase: TestEnemies.InPhase("regroup", 4)) with { Kind = Fighter };

        var moved = Moved([fighter], 0, ShipAt(0, 0), MissileAt(700, 0, 0));

        Assert.NotNull(moved.CurrentPhase.Flank);
    }

    /// <summary>
    /// In a whole fight: the ship launches at a gunship 400 px ahead of it whose flank is turned to it; once the missile
    /// has flown 0.4 s the gunship guards, and no longer when it is gone.
    /// </summary>
    [Fact]
    public void In_a_fight_the_enemies_see_the_ships_missiles()
    {
        var ship = TestShipParameters.Default;
        var gunship = new Enemy(Gunship, new ShipState(new Vec2(400, 0), Vec2.Zero, Math.PI / 2), Gunship.HullPoints);
        var fight = Fight.Start(ship, [TestWeapons.Missile], [gunship]);
        var guarded = new List<bool>();
        for (var step = 0; step < 60; step++)
        {
            var weapons = new WeaponInput(step == 0, gunship.Position);
            fight = fight.Step(ShipInput.None, weapons, ship, TestArenas.Open, 1.0 / 60).Fight;
            guarded.Add(((Enemy)fight.Targets[0]).Phase.Guarding);
        }

        Assert.InRange(guarded.IndexOf(true), 23, 26);
        Assert.False(guarded[^1]);
    }

    /// <summary>The game's own levels: no reaction on Easy, a slow one on Normal, a quicker one on Hard (owner, 2026-12-18).</summary>
    [Theory]
    [InlineData("pirate")]
    [InlineData("brakk-gunship")]
    public void The_games_enemies_react_to_missiles_quicker_at_a_harder_level(string id)
    {
        var catalog = GameDataFiles.Enemies();

        var reactions = Enum.GetValues<Difficulty>().Select(difficulty => ReactionOf(catalog.At(difficulty).Value!.Find(id)!)).ToList();

        Assert.Null(reactions[0]);
        Assert.True(reactions[1] > reactions[2], string.Join(", ", reactions));
    }

    private static double? ReactionOf(EnemyKind kind)
    {
        return kind.Phases.Select(phase => phase.Standoff?.MissileReaction ?? phase.Regroup?.Scatter?.MissileReaction).FirstOrDefault(reaction => reaction is not null);
    }

    /// <summary>A fighter at rest, nose east, on its way to the gathering point (-300, 0) and still 100 px short of it, so the swarm does not leave yet.</summary>
    private static Enemy Gathering(double y)
    {
        return TestEnemies.At(new Vec2(-400, y), 0, phase: TestEnemies.InPhase("regroup", 0.5)) with { Kind = Fighter };
    }

    private static ShipState ShipAt(double x, double y)
    {
        return new ShipState(new Vec2(x, y), Vec2.Zero, 0);
    }
}
