using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>A turret at the origin with <see cref="TestGuns.Gun"/>: range 300, wind-up 1 s, cooldown 2 s, rounds of 10 damage at 500 px/s.</summary>
public class GunStateTests
{
    private const double Step = 0.25;

    private static readonly Vec2 Near = new(200, 0);

    private static readonly Vec2 Far = new(400, 0);

    /// <summary>Steps the gun toward the target, collecting the rounds it fires.</summary>
    private static GunState Run(GunState gun, Vec2 target, int steps, List<Round> rounds, GunParameters? parameters = null)
    {
        var gunParameters = parameters ?? TestGuns.Gun;
        var muzzle = new Muzzle(Vec2.Zero, target * (1 / target.Length), Vec2.Zero);
        for (var step = 0; step < steps; step++)
        {
            var next = gun.Step(gunParameters, target.Length <= gunParameters.Range, muzzle, Step);
            gun = next.Gun;
            if (next.Round is { } round)
            {
                rounds.Add(round);
            }
        }

        return gun;
    }

    [Fact]
    public void A_ready_gun_waits_while_the_ship_is_out_of_range()
    {
        var rounds = new List<Round>();

        var gun = Run(default, Far, 20, rounds);

        Assert.Equal(default, gun);
        Assert.Empty(rounds);
    }

    [Fact]
    public void A_ship_in_range_starts_a_wind_up_that_ends_in_one_round_at_the_ship_then_a_cooldown()
    {
        var rounds = new List<Round>();

        var winding = Run(default, Near, 3, rounds);
        Assert.Equal(new GunState(0.75, 0), winding);
        Assert.Empty(rounds);

        var fired = Run(winding, Near, 1, rounds);
        Assert.Equal(new GunState(0, 2), fired);
        Assert.Equal(new Round(Vec2.Zero, new Vec2(500, 0), 0.6, 10), Assert.Single(rounds));
    }

    [Fact]
    public void A_begun_wind_up_fires_even_after_the_ship_left_the_range()
    {
        var rounds = new List<Round>();

        Run(new GunState(0.5, 0), Far, 2, rounds);

        Assert.Equal(new Vec2(500, 0), Assert.Single(rounds).Velocity);
    }

    [Fact]
    public void After_a_shot_the_gun_cools_down_before_it_winds_up_again()
    {
        var rounds = new List<Round>();

        var cooled = Run(new GunState(0, 2), Near, 8, rounds);
        Assert.Equal(default, cooled);

        var winding = Run(cooled, Near, 1, rounds);
        Assert.Equal(new GunState(0.25, 0), winding);
        Assert.Empty(rounds);
    }

    [Fact]
    public void Only_the_round_that_ends_the_wind_up_opens_a_burst()
    {
        var burst = TestGuns.Gun with { Shots = 2, ShotInterval = 0.1 };
        var muzzle = new Muzzle(Vec2.Zero, new Vec2(1, 0), Vec2.Zero);

        var first = new GunState(0.9, 0).Step(burst, true, muzzle, Step);
        var second = first.Gun.Step(burst, true, muzzle, Step);

        Assert.NotNull(first.Round);
        Assert.True(first.OpensBurst);
        Assert.NotNull(second.Round);
        Assert.False(second.OpensBurst);
    }

    /// <summary>A burst of 3 rounds 0.5 s apart: the first ends the wind-up, the cooldown starts after the last.</summary>
    [Fact]
    public void A_burst_fires_its_rounds_apart_and_cools_down_after_the_last()
    {
        var rounds = new List<Round>();
        var burst = TestGuns.Gun with { Shots = 3, ShotInterval = 0.5 };

        var first = Run(default, Near, 4, rounds, burst);
        Assert.Equal(new GunState(0, 0, 2, 0.5), first);
        Assert.True(first.Firing);
        Assert.Single(rounds);

        var last = Run(first, Far, 4, rounds, burst);
        Assert.Equal(new GunState(0, 2), last);
        Assert.Equal(3, rounds.Count);
    }

    [Fact]
    public void A_round_carries_the_shooters_velocity()
    {
        var muzzle = new Muzzle(new Vec2(5, 0), new Vec2(0, 1), new Vec2(100, 0));

        var step = new GunState(0.9, 0).Step(TestGuns.Gun, false, muzzle, Step);

        Assert.Equal(new Round(new Vec2(5, 0), new Vec2(100, 500), 0.6, 10), step.Round);
    }
}
