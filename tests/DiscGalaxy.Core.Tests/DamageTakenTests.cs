using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The tally of the damage the ship took, by source: a turret's gun, a fighter's gun and a raider's strike.</summary>
public class DamageTakenTests
{
    private static readonly DamageSource Turret = new(RosterShip.Turret, null, ShipAttack.Gun);

    private static readonly DamageSource Fighter = new(RosterShip.Enemy, TestEnemies.Fighter, ShipAttack.Gun);

    private static readonly DamageSource Raider = new(RosterShip.Enemy, TestEnemies.Raider, ShipAttack.Strike);

    private static ShipHit Hit(DamageSource? source, double absorbed, double hullLost, bool destroyed = false)
    {
        return new ShipHit(Vec2.Zero, absorbed + hullLost, absorbed, hullLost, destroyed, source);
    }

    [Fact]
    public void Hits_from_one_source_add_up_their_shield_and_hull_parts_apart()
    {
        var taken = DamageTaken.None.Add([Hit(Fighter, 5, 0), Hit(Fighter, 2, 3), Hit(Fighter, 0, 5)]);

        Assert.Equal([new DamageEntry(Fighter, 7, 8)], taken.Entries);
    }

    /// <summary>The turret hits first for 10, the fighter for 15, the raider for 10: the fighter leads, the turret stays before the raider.</summary>
    [Fact]
    public void Sources_keep_an_entry_each_and_the_most_damage_comes_first()
    {
        var taken = DamageTaken.None.Add([Hit(Turret, 0, 10), Hit(Fighter, 5, 10), Hit(Raider, 10, 0)]);

        Assert.Equal([Turret, Fighter, Raider], taken.Entries.Select(entry => entry.Source));
        Assert.Equal([Fighter, Turret, Raider], taken.ByTotal.Select(entry => entry.Source));
        Assert.Equal([15.0, 10.0, 10.0], taken.ByTotal.Select(entry => entry.Total));
    }

    [Fact]
    public void A_hit_without_a_source_is_left_out()
    {
        var taken = DamageTaken.None.Add([Hit(null, 0, 10), Hit(Turret, 0, 5)]);

        Assert.Equal([new DamageEntry(Turret, 0, 5)], taken.Entries);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void The_killing_blow_is_the_source_of_the_hit_that_destroyed_the_ship(bool raiderDestroys, bool fighterHitsAfter)
    {
        List<ShipHit> hits = [Hit(Turret, 0, 10), Hit(Raider, 0, 90, raiderDestroys)];
        if (fighterHitsAfter)
        {
            // Two hits can land in the step that destroys the ship; the one after the last points takes nothing.
            hits.Add(Hit(Fighter, 0, 0));
        }

        var taken = DamageTaken.None.Add(hits);

        Assert.Equal(raiderDestroys ? Raider : null, taken.KillingBlow);
    }
}
