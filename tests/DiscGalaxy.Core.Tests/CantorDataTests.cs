using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's Choir cantors against the game's hulls, with the values of game/data (decision 0057).</summary>
public class CantorDataTests
{
    private const double Step = 1.0 / 60;

    private const string FightId = "choir-cantors";

    private static readonly ArenaLayout Arena = GameDataFiles.Arena();

    private static readonly WeaponParameters Autocannon = GameDataFiles.Weapons().Weapons.Single(weapon => weapon.Id == "autocannon");

    public static TheoryData<string, Difficulty> HullsAndLevels()
    {
        var data = new TheoryData<string, Difficulty>();
        foreach (var hull in GameDataFiles.Hulls().Hulls)
        {
            foreach (var difficulty in Enum.GetValues<Difficulty>())
            {
                data.Add(hull.Id, difficulty);
            }
        }

        return data;
    }

    private static ShipParameters Hull(string id)
    {
        return GameDataFiles.Hulls().Hulls.Single(hull => hull.Id == id);
    }

    private static EnemyKind CantorAt(Difficulty difficulty)
    {
        return GameDataFiles.Enemies().At(difficulty).Value!.Find("choir-cantor")!;
    }

    private static CrossbeamPart Beam(Difficulty difficulty)
    {
        return CantorAt(difficulty).Phases.Select(phase => phase.Crossbeam).OfType<CrossbeamPart>().Single();
    }

    private static Fight Started(ShipParameters ship, Difficulty difficulty)
    {
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == FightId);
        return Fight.Start(ship, [Autocannon], plan.Targets(Arena, GameDataFiles.Enemies().At(difficulty).Value!).Value!);
    }

    /// <summary>The fight for some seconds, with the ship firing its autocannon where the pilot aims it; null holds its fire.</summary>
    private static Fight Flown(Fight fight, ShipParameters ship, double seconds, Func<Fight, ShipInput> input, Func<Fight, Vec2?>? aim = null)
    {
        for (var time = 0.0; time < seconds && fight.Outcome is null; time += Step)
        {
            var at = aim?.Invoke(fight);
            fight = fight.Step(input(fight), new WeaponInput(at is not null, at ?? Vec2.Zero), ship, Arena, Step).Fight;
        }

        return fight;
    }

    /// <summary>Staying still is no answer, at any level, for any hull.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Their_beam_breaks_a_still_ship(string hullId, Difficulty difficulty)
    {
        var ship = Hull(hullId);

        var fight = Flown(Started(ship, difficulty), ship, 25, _ => ShipInput.None);

        Assert.Equal(FightOutcome.Lost, fight.Outcome);
        Assert.Equal(ShipAttack.Crossbeam, Assert.Single(fight.Damage.Entries).Source.Attack);
    }

    /// <summary>Nor is the shield alone, raised as the beam starts to burn: the burn outlasts it.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void The_shield_alone_does_not_cover_a_still_ship(string hullId, Difficulty difficulty)
    {
        var ship = Hull(hullId);
        Assert.True(Beam(difficulty).BurnSeconds > ship.Shield.MaxSeconds, "One shield covers the whole burn.");

        var fight = Flown(Started(ship, difficulty), ship, 60, flown => ShipInput.None with { Shield = Crossbeams.Of(flown.Targets, Arena).Any(beam => beam.Warning >= 0.97) });

        Assert.Equal(FightOutcome.Lost, fight.Outcome);
        Assert.True(fight.Damage.Entries.Sum(entry => entry.Shield) > 0, "The shield took nothing.");
    }

    /// <summary>
    /// There is no safe place to wait: every hull that stays anywhere up to the wall, whichever way it points, is burned
    /// within 30 s. Closer than 40 px to the wall no hull fits with its nose to it; the wall pushes it in.
    /// </summary>
    [Theory]
    [InlineData(1000, 0.3)]
    [InlineData(2000, 2.5)]
    [InlineData(2300, 4.0)]
    [InlineData(2400, 1.2)]
    [InlineData(2460, 5.5)]
    public void They_burn_a_still_ship_up_to_the_wall(double fromCenter, double bearing)
    {
        double[] turns = [0, Math.PI / 2, Math.PI];
        foreach (var (ship, turn) in GameDataFiles.Hulls().Hulls.SelectMany(hull => turns.Select(turn => (hull, turn))))
        {
            var started = Started(ship, Difficulty.Easy);
            var motion = new ShipState(Vec2.FromAngle(bearing) * fromCenter, Vec2.Zero, bearing + turn);

            var fight = Flown(started with { Ship = started.Ship with { Motion = motion } }, ship, 30, _ => ShipInput.None);

            Assert.True(fight.Damage.Entries.Sum(entry => entry.Hull) >= 30, $"{ship.Id} with its nose turned {turn:0.0} lost only {ship.HullPoints - fight.Ship.Hull:0}.");
        }
    }

    /// <summary>One answer: a gun that keeps on one of them breaks it, and then the other, before the beam breaks the ship.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void A_ship_that_leaves_the_line_and_shoots_one_after_the_other_wins(string hullId, Difficulty difficulty)
    {
        var ship = Hull(hullId);

        var fight = Flown(Started(ship, difficulty), ship, 40, LeavesTheLine, flown => LeadOn(flown, flown.Targets.First(target => !target.IsBroken)));

        Assert.Equal(FightOutcome.Won, fight.Outcome);
        Assert.True(fight.Ship.Hull > ship.HullPoints / 2, $"Only {fight.Ship.Hull:0} of {ship.HullPoints} hull left.");
    }

    /// <summary>The last one alone has no beam, and its gun is weak: a still ship lasts far longer than under the beam.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void The_last_one_has_only_a_weak_gun(Difficulty difficulty)
    {
        const double Seconds = 20;
        var ship = GameDataFiles.Ship();
        var started = Started(ship, difficulty);

        var fight = Flown(started with { Targets = [started.Targets[0].Damaged(1000), started.Targets[1]] }, ship, Seconds, _ => ShipInput.None);

        var entry = Assert.Single(fight.Damage.Entries);
        Assert.Equal(ShipAttack.Gun, entry.Source.Attack);
        Assert.InRange(entry.Hull / Seconds, 1, Beam(difficulty).DamagePerSecond / 4);
    }

    /// <summary>What the pilot learned holds at every level: the warning, the burn, the damage and the width.</summary>
    [Theory]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void The_beam_is_the_same_at_every_level_but_follows_better(Difficulty difficulty)
    {
        var easy = Beam(Difficulty.Easy);
        var beam = Beam(difficulty);

        Assert.Equal(easy with { Follow = beam.Follow }, beam);
        Assert.InRange(beam.Follow, easy.Follow + 0.01, 0.9);
    }

    /// <summary>A quarter into a warning the ship flies off across the line, to the side it is on, until it is 170 px away; else it brakes. Once one is broken it circles the other, so that no asteroid stays between them.</summary>
    private static ShipInput LeavesTheLine(Fight fight)
    {
        var ship = fight.Ship.Motion;
        if (fight.Targets.FirstOrDefault(target => target.IsBroken) is not null)
        {
            var toLast = fight.Targets.First(target => !target.IsBroken).Position - ship.Position;
            var circling = Toward(ship, toLast) with { Strafe = 1 };
            return toLast.Length > 250 ? circling : circling with { Thrust = 0 };
        }

        if (Crossbeams.Of(fight.Targets, Arena).FirstOrDefault() is not { Warning: > 0.25 } beam)
        {
            return ShipInput.None with { Brake = 1 };
        }

        var off = ship.Position - beam.Line.NearestPoint(ship.Position);
        if (off.Length > 170)
        {
            return ShipInput.None with { Brake = 1 };
        }

        var across = (beam.Line.To - beam.Line.From).Rotated(Math.PI / 2);
        var away = off.Dot(across) + (ship.Velocity.Dot(across) / 2) >= 0 ? across : across * -1;
        return Toward(ship, away);
    }

    private static ShipInput Toward(ShipState ship, Vec2 way)
    {
        var gap = Math.IEEERemainder(way.Angle - ship.Heading, Math.Tau);
        return ShipInput.None with { Turn = Math.Clamp(gap * 4, -1, 1), Thrust = Math.Abs(gap) < 1.2 ? 1 : 0 };
    }

    /// <summary>Where an autocannon round fired now meets the target.</summary>
    private static Vec2 LeadOn(Fight fight, ITarget target)
    {
        var ship = fight.Ship.Motion;
        var speed = Autocannon.Cannon!.RoundSpeed;
        return target.Position + ((target.Velocity - ship.Velocity) * ((target.Position - ship.Position).Length / speed));
    }
}
