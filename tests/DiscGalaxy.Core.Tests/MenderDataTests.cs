using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's Rustborn menders in their fight, with the values of game/data (decision 0048), at every level.</summary>
public class MenderDataTests
{
    private const double Step = 1.0 / 60;

    private static EnemyCatalog At(Difficulty difficulty)
    {
        return GameDataFiles.Enemies().At(difficulty).Value!;
    }

    private static MendPart Mend(EnemyKind kind)
    {
        return kind.Phases.First(phase => phase.Mend is not null).Mend!;
    }

    private static Fight Pair(ShipParameters ship, Difficulty difficulty)
    {
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == "rustborn-menders");
        return Fight.Start(ship, [], plan.Targets(GameDataFiles.Arena(), At(difficulty)).Value!);
    }

    /// <summary>The pair's guns hurt a ship that stays or circles, and with no one to mend they never leave off.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, ShipFlight.Still, 100)]
    [InlineData(Difficulty.Normal, ShipFlight.Still, 100)]
    [InlineData(Difficulty.Hard, ShipFlight.Still, 100)]
    [InlineData(Difficulty.Easy, ShipFlight.Circle, 20)]
    [InlineData(Difficulty.Normal, ShipFlight.Circle, 20)]
    [InlineData(Difficulty.Hard, ShipFlight.Circle, 20)]
    public void The_pair_hurts_a_ship_that_stays_or_circles(Difficulty difficulty, ShipFlight flight, double least)
    {
        const double Seconds = 40;
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 10_000 };
        var fight = Pair(ship, difficulty);

        for (var seconds = 0.0; seconds < Seconds; seconds += Step)
        {
            fight = fight.Step(ShipFlights.Input(flight, fight.Ship.Motion, fight.Targets[0].Position, arena), WeaponInput.None, ship, arena, Step).Fight;
        }

        var lost = ship.HullPoints - fight.Ship.Hull;
        Assert.True(lost >= least, $"Only {lost:0} hull lost in {Seconds} s.");
    }

    /// <summary>One of the pair is hit hard and then left alone: within a few passes the other mends it, but part of the damage stays.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void The_other_mends_the_one_that_was_hit(Difficulty difficulty)
    {
        const double Seconds = 30;
        const double Damage = 50;
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 10_000 };
        var fight = Pair(ship, difficulty);
        fight = fight with { Targets = [fight.Targets[0].Damaged(Damage), fight.Targets[1]] };
        var links = new HashSet<MendLink>();

        for (var seconds = 0.0; seconds < Seconds; seconds += Step)
        {
            fight = fight.Step(ShipInput.None, WeaponInput.None, ship, arena, Step).Fight;
            links.UnionWith(Mending.Links(fight.Targets));
        }

        var patient = (Enemy)fight.Targets[0];
        Assert.Equal([new MendLink(1, 0)], links);
        Assert.Equal(patient.FullHull - (Damage * (1 - patient.Kind.Repair!.Share)), patient.Hull, 6);
    }

    /// <summary>The other way to beat them: with the mender at its place beside its patient, one missile's blast on the patient catches both.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void One_missile_catches_both(Difficulty difficulty)
    {
        var kind = At(difficulty).Find("rustborn-mender")!;
        var weapon = GameDataFiles.Weapons().Weapons.Single(entry => entry.Id == "missile").Missile!;
        var mender = new Vec2(0, 600);
        var patient = mender + new Vec2(Mend(kind).Distance, 0);
        ITarget[] targets = [new Enemy(kind, new ShipState(patient, Vec2.Zero, 0), kind.HullPoints), new Enemy(kind, new ShipState(mender, Vec2.Zero, 0), kind.HullPoints)];
        IReadOnlyList<Missile> missiles = [new Missile(patient - new Vec2(0, 200), Math.PI / 2, 5, 0, weapon)];

        while (missiles.Count > 0)
        {
            var step = MissileFlight.Step(missiles, targets, TestArenas.Open, Step);
            missiles = step.Missiles;
            targets = [.. step.Targets];
        }

        Assert.All(targets, target => Assert.True(target.Hull < target.FullHull, "The blast missed one."));
    }

    /// <summary>Both of its mends, after a gun pass and after breaking away, have the same values at every level.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void Both_of_its_mends_are_alike(Difficulty difficulty)
    {
        var mends = At(difficulty).Find("rustborn-mender")!.Phases.Select(phase => phase.Mend).OfType<MendPart>().ToList();

        Assert.Equal(2, mends.Count);
        Assert.Equal(mends[0] with { Kinds = mends[1].Kinds }, mends[1]);
    }

    /// <summary>A mender mends the raider as well (the mixed fights of M10 task 5), and can restore part of its damage.</summary>
    [Fact]
    public void It_mends_its_own_kind_and_the_raider()
    {
        Assert.Equal(["rustborn-mender", "rustborn-raider"], Mend(GameDataFiles.Enemy("rustborn-mender")).Kinds);
        Assert.InRange(GameDataFiles.Enemy("rustborn-raider").Repair!.Share, 0.1, 0.9);
    }
}
