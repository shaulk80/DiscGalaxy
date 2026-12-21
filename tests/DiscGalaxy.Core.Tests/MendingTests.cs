using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Mender"/> (decision 0048): whom it mends, when its link is on, what the link restores and
/// how its mend ends. The ship lies still at the origin; the enemies lie to its east.
/// </summary>
public class MendingTests
{
    private const double Step = 0.1;

    private static readonly ShipState Ship = new(Vec2.Zero, Vec2.Zero, 0);

    private static readonly Vec2 Near = new(500, 0);

    private static readonly Vec2 Beside = new(560, 0);

    private static Surroundings Around(IReadOnlyList<ITarget> targets, int self)
    {
        return new Surroundings(Ship, targets, self, TestArenas.Open, 0);
    }

    /// <summary>One step of all targets, each seeing them as they were before it, as in a fight.</summary>
    private static List<ITarget> Moved(IReadOnlyList<ITarget> targets)
    {
        return [.. targets.Select((target, index) => target.Moved(Around(targets, index), Step))];
    }

    private static Enemy Hurt(EnemyKind kind, double damage)
    {
        return (Enemy)new Enemy(kind, new ShipState(Beside, Vec2.Zero, 0), kind.HullPoints).Damaged(damage);
    }

    /// <summary>Whom the mender at that index picks in the next step; null for no one.</summary>
    private static int? Patient(IReadOnlyList<ITarget> targets, int mender)
    {
        return TestEnemies.Mend.Counted((Enemy)targets[mender], Around(targets, mender), Step).Patient;
    }

    /// <summary>
    /// A mender with 4 points of its own to restore (after 8 of damage) mends one of its kind or a raider that has more,
    /// but not one hurt as much or less, a broken one, or a kind it does not name.
    /// </summary>
    [Theory]
    [InlineData("mender", 10, true)]
    [InlineData("raider", 10, true)]
    [InlineData("mender", 8, false)]
    [InlineData("mender", 0, false)]
    [InlineData("mender", 40, false)]
    [InlineData("gunship", 10, false)]
    public void It_mends_a_kind_it_names_that_is_hurt_more_than_itself(string kindId, double damage, bool mends)
    {
        var kind = kindId switch
        {
            "mender" => TestEnemies.Mender,
            "raider" => TestEnemies.Raider,
            _ => TestEnemies.Gunship,
        };
        ITarget[] targets = [TestEnemies.MenderAt(Near, damage: 8), Hurt(kind, damage)];

        Assert.Equal(mends ? 1 : null as int?, Patient(targets, 0));
    }

    [Fact]
    public void It_picks_the_one_with_the_most_hull_to_restore()
    {
        ITarget[] targets = [Hurt(TestEnemies.Raider, 10), TestEnemies.MenderAt(Near), Hurt(TestEnemies.Raider, 20), Hurt(TestEnemies.Raider, 15)];

        Assert.Equal(2, Patient(targets, 1));
    }

    /// <summary>The link needs 1 s without a hit on the mender and at most 200 px, from center to center; the patient may be hit all the time.</summary>
    [Theory]
    [InlineData(1, 200, false, true)]
    [InlineData(0.9, 200, false, false)]
    [InlineData(1, 201, false, false)]
    [InlineData(1, 200, true, false)]
    public void Its_link_needs_calm_and_a_patient_in_range(double calm, double distance, bool patientBroken, bool linked)
    {
        var patient = TestEnemies.MenderAt(Near, "run-in", damage: patientBroken ? 40 : 20, calm: 0);
        ITarget[] targets = [patient, TestEnemies.MenderAt(Near + new Vec2(distance, 0), calm: calm, patient: 0)];

        var links = Mending.Links(targets);

        Assert.Equal(linked ? [new MendLink(1, 0)] : [], links);
    }

    /// <summary>Hit for 20 of 40, a patient gets 10 points a second for 1 s, and no more: half of the damage stays, however long the link is on.</summary>
    [Theory]
    [InlineData(5, 25)]
    [InlineData(10, 30)]
    [InlineData(20, 30)]
    public void Its_link_restores_part_of_the_damage(int steps, double hull)
    {
        List<ITarget> targets = [TestEnemies.MenderAt(Near, "break-away", damage: 20, calm: 0), TestEnemies.MenderAt(Beside, patient: 0)];

        for (var step = 0; step < steps; step++)
        {
            // Held in place, so only the link is measured.
            targets = [.. Moved(targets).Zip(targets, (moved, before) => (ITarget)((Enemy)moved with { Motion = ((Enemy)before).Motion, Phase = ((Enemy)before).Phase }))];
        }

        Assert.Equal(hull, targets[0].Hull, 9);
    }

    /// <summary>
    /// Whom it mends is the enemy at index 0 or none. The mend succeeds once that one has nothing left to restore and has
    /// been left alone for 1 s; a hit after the link was on cuts it short, one before only starts its calm again.
    /// </summary>
    [Theory]
    [InlineData(null, 20, 9, 9, false, 1, PhaseOutcome.Miss)]
    [InlineData(0, 20, 0, 9, true, 1, PhaseOutcome.Going)]
    [InlineData(0, 20, 0, 0.5, true, 1, PhaseOutcome.Miss)]
    [InlineData(0, 20, 0, 0.5, false, 1, PhaseOutcome.Going)]
    [InlineData(0, 20, 0, 9, true, 5, PhaseOutcome.Miss)]
    [InlineData(0, 0, 0.5, 9, true, 1, PhaseOutcome.Going)]
    [InlineData(0, 0, 1, 9, true, 1, PhaseOutcome.Success)]
    public void The_mend_ends_when_it_is_done_cut_or_out_of_time(int? patient, double damage, double patientCalm, double calm, bool linked, double seconds, PhaseOutcome expected)
    {
        var mender = TestEnemies.MenderAt(Beside, calm: calm, patient: patient, linked: linked);
        mender = mender with { Phase = mender.Phase with { Seconds = seconds } };
        ITarget[] targets = [TestEnemies.MenderAt(Near, "run-in", damage, patientCalm), mender];

        Assert.Equal(expected, TestEnemies.Mend.Outcome(mender, Around(targets, 1)));
    }

    /// <summary>The way to beat it: any hit on the one that mends cuts the link in that moment, and it flies off.</summary>
    [Fact]
    public void A_hit_on_the_mender_cuts_the_link()
    {
        List<ITarget> targets = Moved([TestEnemies.MenderAt(Near, "run-in", damage: 20), TestEnemies.MenderAt(Beside)]);
        Assert.Equal([new MendLink(1, 0)], Mending.Links(targets));

        targets[1] = targets[1].Damaged(1);

        Assert.Empty(Mending.Links(targets));
        Assert.Equal("break-away", ((Enemy)Moved(targets)[1]).CurrentPhase.Name);
    }

    /// <summary>Two that mend, the one hurt more first or second in the fight: only the one hurt less has a patient, and the other fights on.</summary>
    [Theory]
    [InlineData(20, 10, 1)]
    [InlineData(10, 20, 0)]
    public void Only_the_one_hurt_less_of_a_pair_mends(double firstDamage, double secondDamage, int mender)
    {
        List<ITarget> targets = Moved([TestEnemies.MenderAt(Near, damage: firstDamage), TestEnemies.MenderAt(Beside, damage: secondDamage)]);

        Assert.Equal([new MendLink(mender, 1 - mender)], Mending.Links(targets));
        Assert.Equal("break-away", ((Enemy)targets[1 - mender]).CurrentPhase.Name);
    }

    /// <summary>Two menders pick the same raider in one step: from the next step on only the first in the fight mends it.</summary>
    [Fact]
    public void An_enemy_has_one_mender_at_a_time()
    {
        List<ITarget> targets = Moved([TestEnemies.MenderAt(Near), TestEnemies.MenderAt(Beside), Hurt(TestEnemies.Raider, 20)]);

        targets = Moved(targets);

        Assert.Equal([new MendLink(0, 2)], Mending.Links(targets));
    }

    /// <summary>A patient 60 px off its place 150 px away from it: it comes to its place on the patient's side away from the ship and stays there.</summary>
    [Fact]
    public void It_flies_beside_its_patient_away_from_the_ship()
    {
        const double Frame = 1.0 / 60;
        var patient = TestEnemies.MenderAt(Near, "run-in", damage: 20, calm: 0);
        ITarget mender = TestEnemies.MenderAt(new Vec2(500, 150), patient: 0);

        for (var step = 0; step < 240; step++)
        {
            mender = mender.Moved(Around([patient, mender], 1), Frame);
        }

        Assert.InRange((mender.Position - (Near + new Vec2(TestEnemies.Mend.Distance, 0))).Length, 0, 40);
    }

    /// <summary>One that does not repair itself never shows as repairing, however long it is left alone.</summary>
    [Fact]
    public void It_does_not_repair_itself()
    {
        var alone = TestEnemies.MenderAt(Near, "run-in", damage: 20);

        var moved = (Enemy)Moved([alone])[0];

        Assert.False(moved.Repairing);
        Assert.Equal(alone.Hull, moved.Hull);
    }
}
