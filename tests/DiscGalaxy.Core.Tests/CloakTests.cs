using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>A cloak (decision 0059) on any enemy: when it comes on and goes off, what breaks it, and that no attack comes out of one.</summary>
public class CloakTests
{
    private const double Step = 0.1;

    private static readonly CloakParameters Cloak = TestEnemies.Cloak;

    private static readonly ShipState StillShip = new(Vec2.Zero, Vec2.Zero, 0);

    /// <summary>On for 2 s, then 3 s to recover; from ready it comes on only when it may.</summary>
    [Theory]
    [InlineData(0, 0, true, 2, 0)]
    [InlineData(0, 0, false, 0, 0)]
    [InlineData(1, 0, false, 0.9, 0)]
    [InlineData(0.05, 0, true, 0, 3)]
    [InlineData(0, 1, true, 0, 0.9)]
    [InlineData(0, 0.05, true, 0, 0)]
    public void A_cloak_runs_down_recovers_and_comes_on_again(double left, double recovery, bool mayStart, double expectedLeft, double expectedRecovery)
    {
        var stepped = new CloakState(left, recovery).Step(Cloak, mayStart, false, Step);

        Assert.Equal(expectedLeft, stepped.Left, 9);
        Assert.Equal(expectedRecovery, stepped.Recovery, 9);
    }

    /// <summary>To get away it cloaks before it has recovered, once in 6 s, and not when it has no way to (no "evade").</summary>
    [Theory]
    [InlineData(true, 2, 0, true)]
    [InlineData(true, 2, 0.05, true)]
    [InlineData(true, 2, 1, false)]
    [InlineData(false, 2, 0, false)]
    public void Getting_away_does_not_wait_for_the_recovery(bool evades, double recovery, double wait, bool cloaks)
    {
        var cloak = evades ? TestEnemies.Evader.Cloak! : Cloak;

        var stepped = new CloakState(0, recovery, wait).Step(cloak, false, true, Step);

        Assert.Equal(cloaks, stepped.On);
        Assert.Equal(cloaks ? 6 : Math.Max(0, wait - Step), stepped.EvadeWait, 9);
    }

    /// <summary>A missile locked on it is noticed 0.5 s after its launch; a missile on another target, or one without a lock, is not. While it winds its gun up it does not get away.</summary>
    [Theory]
    [InlineData(0, 0.6, 0, true)]
    [InlineData(0, 0.4, 0, false)]
    [InlineData(1, 0.6, 0, false)]
    [InlineData(null, 0.6, 0, false)]
    [InlineData(0, 0.6, 0.2, false)]
    public void It_gets_away_from_a_missile_it_notices_unless_it_is_attacking(int? target, double flown, double windUp, bool cloaks)
    {
        var enemy = TestEnemies.StalkerAt(new Vec2(300, 0), cloak: new CloakState(0, 2), gun: new GunState(windUp, 0)) with { Kind = TestEnemies.Evader };
        var other = TestEnemies.At(new Vec2(-500, 0), 0);
        var weapon = MissileWeapon();
        var around = new Surroundings(StillShip, [enemy, other], 0, TestArenas.Open, 0) { Missiles = [new Missile(Vec2.Zero, 0, weapon.FlightSeconds - flown, target, weapon)] };

        Assert.Equal(cloaks, enemy.Moved(around, 0.01).IsCloaked);
    }

    /// <summary>It gets away once it lost 8 hull points in plain sight since its last cloak, in one hit or several.</summary>
    [Theory]
    [InlineData(new[] { 8.0 }, true)]
    [InlineData(new[] { 4.0, 4.0 }, true)]
    [InlineData(new[] { 4.0, 3.0 }, false)]
    public void It_gets_away_from_enough_hits(double[] hits, bool cloaks)
    {
        var enemy = TestEnemies.StalkerAt(new Vec2(300, 0), cloak: new CloakState(0, 2)) with { Kind = TestEnemies.Evader };
        var hurt = (Enemy)hits.Aggregate((ITarget)enemy, (target, damage) => target.Damaged(damage));

        var moved = (Enemy)hurt.Moved(TestEnemies.Alone(hurt, StillShip, TestArenas.Open), 0.01);

        Assert.Equal(cloaks, moved.IsCloaked);
        Assert.Equal(cloaks ? 0 : hits.Sum(), moved.Cloak.HullLost);
    }

    /// <summary>It settles in the first 0.5 s of its 2 s: a hit then hurts, but does not break it. Every hit costs hull points.</summary>
    [Theory]
    [InlineData(1.9, 5, true)]
    [InlineData(1.51, 5, true)]
    [InlineData(1.5, 5, false)]
    [InlineData(0.1, 0.1, false)]
    [InlineData(1.0, 0, true)]
    public void A_hit_on_a_settled_cloak_breaks_it(double left, double damage, bool stays)
    {
        var enemy = TestEnemies.StalkerAt(new Vec2(300, 0), cloak: new CloakState(left));

        var hit = (Enemy)enemy.Damaged(damage);

        Assert.Equal(enemy.Hull - damage, hit.Hull);
        Assert.Equal(stays, hit.IsCloaked);
        Assert.Equal(stays ? new CloakState(left) : new CloakState(0, Cloak.Recover), hit.Cloak);
    }

    [Fact]
    public void A_broken_up_enemy_is_not_cloaked()
    {
        var enemy = TestEnemies.StalkerAt(new Vec2(300, 0), cloak: new CloakState(1.9));

        Assert.False(enemy.Damaged(enemy.Hull).IsCloaked);
    }

    public static TheoryData<string> Kinds()
    {
        return [.. Cloaked.Select(kind => kind.Id)];
    }

    private static readonly IReadOnlyList<EnemyKind> Cloaked =
    [
        .. new[] { TestEnemies.Fighter, TestEnemies.Gunship, TestEnemies.Raider, TestEnemies.Mortar, TestEnemies.Boat, TestEnemies.Minelayer, TestEnemies.Verger, TestEnemies.Stalker }
            .Select(kind => kind with { Cloak = Cloak }),
    ];

    /// <summary>Whatever weapon and phases it has, it cloaks, it attacks, and it is in plain sight from the first moment it warns of an attack.</summary>
    [Theory]
    [MemberData(nameof(Kinds))]
    public void Any_enemy_can_wear_a_cloak_and_never_attacks_out_of_it(string id)
    {
        var kind = Cloaked.Single(kind => kind.Id == id);
        var fight = Fight.Start(TestShipParameters.Default with { HullPoints = 10_000 }, [TestWeapons.Cannon], [Enemy.Start(kind, new Vec2(350, 0))]);
        var cloaks = 0;
        var attacks = 0;
        for (var step = 0; step < 60 * 40; step++)
        {
            var stepped = fight.Step(ShipInput.None, WeaponInput.None, TestShipParameters.Default, TestArenas.Open, 1.0 / 60);
            fight = stepped.Fight;
            var enemy = fight.Targets[0];
            cloaks += stepped.Cues.Count(cue => cue.Kind == CueKind.CloakOn);
            attacks += stepped.Fired.Count + stepped.Strikers.Count;
            Assert.False(enemy.IsCloaked && (enemy.WindUpFraction > 0 || stepped.Fired.Count > 0 || stepped.Strikers.Count > 0), $"It attacks out of its cloak at {fight.Seconds:0.0} s.");
        }

        Assert.True(cloaks > 0, "It never cloaked.");
        Assert.True(attacks > 0, "It never attacked.");
    }

    /// <summary>
    /// It flies at full thrust after a ship far ahead that points at it. Its own top speed is 300 px/s, 400 in the cloak; out of
    /// it the speed fades as it brakes, 50 px/s each second, and does not drop at once.
    /// </summary>
    [Theory]
    [InlineData(1.5, 0, 300, 340)]
    [InlineData(1.5, 0, 390, 400)]
    [InlineData(0, 2, 400, 395)]
    [InlineData(0, 2, 290, 300)]
    public void Its_speed_limit_is_higher_in_the_cloak_and_fades_after_it(double left, double recovery, double speed, double expected)
    {
        var ship = new ShipState(new Vec2(5000, 0), Vec2.Zero, 0);
        var enemy = TestEnemies.StalkerAt(Vec2.Zero, 0, new CloakState(left, recovery));
        enemy = enemy with { Motion = enemy.Motion with { Velocity = new Vec2(speed, 0) } };

        var flown = enemy.Moved(TestEnemies.Alone(enemy, ship, TestArenas.Open), Step);

        // It turns a little as it flies, so a hair of the speed goes sideways.
        Assert.Equal(expected, flown.Velocity.Length, 1);
    }

    /// <summary>A missile locked before the cloak came on keeps turning after the enemy; one on an enemy that gets away in its cloak loses its lock and flies straight on.</summary>
    [Theory]
    [InlineData(false, 1, true)]
    [InlineData(true, 1, false)]
    [InlineData(true, 0, true)]
    public void A_missile_that_locked_before_follows_unless_it_is_shaken_off(bool evades, double cloakLeft, bool follows)
    {
        var enemy = TestEnemies.StalkerAt(new Vec2(300, 300), cloak: new CloakState(cloakLeft)) with { Kind = evades ? TestEnemies.Evader : TestEnemies.Stalker };

        var steered = new Missile(Vec2.Zero, 0, 2, 0, MissileWeapon()).Steered([enemy], Step);

        Assert.Equal(follows, steered.Heading > 0);
        Assert.Equal(follows ? 0 : null, steered.Target);
    }

    private static MissileParameters MissileWeapon()
    {
        return GameDataFiles.Weapons().Weapons.First(weapon => weapon.Missile is not null).Missile!;
    }

    [Theory]
    [InlineData(0, 1.9, CueKind.CloakOn, "cloak-on")]
    [InlineData(1.0, 0, CueKind.CloakOff, "cloak-off")]
    [InlineData(1.0, 0.9, null, null)]
    [InlineData(0, 0, null, null)]
    public void A_cloak_cues_when_it_comes_on_and_goes_off(double before, double after, CueKind? expected, string? sound)
    {
        var place = new Vec2(300, 0);
        var other = TestEnemies.At(new Vec2(-500, 0), 0);

        var cues = FightCues.Cloaks([other, TestEnemies.StalkerAt(place, cloak: new CloakState(before))], [other, TestEnemies.StalkerAt(place, cloak: new CloakState(after))]);

        IReadOnlyList<FightCue> wanted = expected is { } kind ? [new FightCue(kind, place, 1, sound)] : [];
        Assert.Equal(wanted, cues);
    }

    [Fact]
    public void An_enemy_that_breaks_up_in_its_cloak_cues_only_its_break_up()
    {
        var cloaked = TestEnemies.StalkerAt(new Vec2(300, 0), cloak: new CloakState(1));

        Assert.Empty(FightCues.Cloaks([cloaked], [cloaked.Damaged(cloaked.Hull)]));
    }

    /// <summary>An enemy without a cloak flies on its own engines alone.</summary>
    [Fact]
    public void An_enemy_without_a_cloak_never_cloaks()
    {
        ITarget enemy = TestEnemies.At(new Vec2(300, 0), 0);
        for (var step = 0; step < 50; step++)
        {
            enemy = enemy.Moved(new Surroundings(StillShip, [enemy], 0, TestArenas.Open, 0), Step);
            Assert.False(enemy.IsCloaked);
        }
    }
}
