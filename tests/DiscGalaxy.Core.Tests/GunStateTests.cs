using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>A turret at the origin with <see cref="TestGuns.Gun"/>: range 300, wind-up 1 s, cooldown 2 s, rounds of 10 damage at 500 px/s.</summary>
public class GunStateTests
{
    private const double Step = 0.25;

    private static readonly Vec2 Near = new(200, 0);

    private static readonly Vec2 Far = new(400, 0);

    /// <summary>Steps the gun toward the target, collecting the rounds it fires.</summary>
    private static GunState Run(GunState gun, Vec2 target, int steps, List<Round> rounds)
    {
        for (var step = 0; step < steps; step++)
        {
            var next = gun.Step(TestGuns.Gun, Vec2.Zero, target, Step);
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
}
