using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The game's Brakk mortar against the game's hulls, with the values of game/data (decision 0046): what its first salvo
/// does to a ship that flies by a script.
/// </summary>
public class MortarSalvoTests
{
    private const double Step = 1.0 / 60;

    /// <summary>The ship flies alone this long first, so it is at its speed when the mortar comes.</summary>
    private const double RunUpSeconds = 4;

    /// <summary>Longer than the wind-up, the salvo and the last shell's flight at any level.</summary>
    private const double SalvoSeconds = 5;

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

    private static EnemyKind MortarAt(Difficulty difficulty)
    {
        return GameDataFiles.Enemies().At(difficulty).Value!.Find("brakk-mortar")!;
    }

    /// <summary>A fight in an empty arena: the ship after its run-up by the input, the mortar at its distance from it, to the side of its path.</summary>
    private static Fight Meeting(ShipParameters ship, EnemyKind kind, ShipInput input)
    {
        var fight = Fight.Start(ship, [], []);
        for (var seconds = 0.0; seconds < RunUpSeconds; seconds += Step)
        {
            fight = fight.Step(input, WeaponInput.None, ship, TestArenas.Open, Step).Fight;
        }

        var motion = fight.Ship.Motion;
        var side = Vec2.FromAngle(motion.Heading + (Math.PI / 2));
        var distance = kind.Phases[0].Bombard!.Distance;
        return fight with { Targets = [Enemy.Start(kind, motion.Position + (side * distance))] };
    }

    private static Fight AfterSalvo(Fight fight, ShipParameters ship, Func<Fight, ShipInput> input)
    {
        for (var seconds = 0.0; seconds < SalvoSeconds && fight.Outcome is null; seconds += Step)
        {
            fight = fight.Step(input(fight), WeaponInput.None, ship, TestArenas.Open, Step).Fight;
        }

        return fight;
    }

    /// <summary>The plan's condition (M10 task 1): a ship that stays still, flies straight on or circles either way is hit by the salvo.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void A_salvo_hits_a_still_a_straight_and_a_circling_ship(string hullId, Difficulty difficulty)
    {
        var ship = Hull(hullId);
        var kind = MortarAt(difficulty);
        ShipInput[] flights =
        [
            ShipInput.None,
            ShipInput.None with { Thrust = 1 },
            ShipInput.None with { Thrust = 1, Turn = 0.2 },
            ShipInput.None with { Thrust = 1, Turn = -0.2 },
        ];

        var hurt = flights.Select(flight => ship.HullPoints - AfterSalvo(Meeting(ship, kind, flight), ship, _ => flight).Ship.Hull).ToList();

        Assert.True(hurt.TrueForAll(damage => damage >= kind.Mortar!.Damage), $"Hull lost still, straight, circling right, left: {string.Join(", ", hurt)}.");
    }

    /// <summary>A still ship that holds its shield from just before the first burst still loses hull to the same salvo.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void One_shield_does_not_cover_a_salvo(string hullId, Difficulty difficulty)
    {
        const double EarlySeconds = 0.1;
        var ship = Hull(hullId);
        var kind = MortarAt(difficulty);
        var raised = false;

        var after = AfterSalvo(Meeting(ship, kind, ShipInput.None), ship, fight =>
        {
            raised |= fight.HostileShells.Any(shell => shell.Age >= kind.Mortar!.FlightSeconds - EarlySeconds);
            return ShipInput.None with { Shield = raised };
        });

        var taken = Assert.Single(after.Damage.Entries);
        Assert.True(taken.Shield > 0, "The shield took nothing.");
        Assert.True(taken.Hull > 0, "The shield took the whole salvo.");
    }

    /// <summary>The owner's hand test (M10 task 1): a still ship is hit by two shells of a salvo on Easy and Normal, and on Hard by all four, with its nose any way.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void On_hard_every_shell_hits_a_still_ship(string hullId, Difficulty difficulty)
    {
        var ship = Sturdy(Hull(hullId));
        var kind = MortarAt(difficulty);
        var hits = difficulty == Difficulty.Hard ? 4 : 2;

        for (var heading = 0.0; heading < Math.Tau; heading += Math.PI / 4)
        {
            var meeting = Meeting(ship, kind, ShipInput.None);
            var turned = meeting with { Ship = meeting.Ship with { Motion = meeting.Ship.Motion with { Heading = heading } } };

            var after = AfterFirstSalvo(turned, ship, ShipInput.None);

            Assert.Equal(hits * kind.Mortar!.Damage, ship.HullPoints - after.Ship.Hull, 6);
        }
    }

    /// <summary>The last spot on Hard lies ahead of a still ship, for one that sets off just as that shell is lobbed; the fast hull outruns it.</summary>
    [Theory]
    [InlineData("balanced", Difficulty.Easy, false)]
    [InlineData("balanced", Difficulty.Hard, true)]
    [InlineData("heavy", Difficulty.Hard, true)]
    [InlineData("fast", Difficulty.Hard, false)]
    public void On_hard_the_last_shell_waits_for_a_still_ship_that_sets_off(string hullId, Difficulty difficulty, bool isHit)
    {
        var ship = Sturdy(Hull(hullId));
        var kind = MortarAt(difficulty);
        var lastShellDue = new GunState(0, 0, 1, Step);
        var meeting = Meeting(ship, kind, ShipInput.None);
        var fight = meeting with { Targets = [((Enemy)meeting.Targets[0]) with { Gun = lastShellDue }] };

        fight = fight.Step(ShipInput.None, WeaponInput.None, ship, TestArenas.Open, Step).Fight;
        Assert.Single(fight.HostileShells);
        while (fight.HostileShells.Count > 0)
        {
            fight = fight.Step(ShipInput.None with { Thrust = 1 }, WeaponInput.None, ship, TestArenas.Open, Step).Fight;
        }

        Assert.Equal(isHit, fight.Ship.Hull < ship.HullPoints);
    }

    /// <summary>The mortar has no minimum range: a still ship right beside it loses as much to a salvo as one far away.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void A_ship_beside_the_mortar_is_not_safe(string hullId, Difficulty difficulty)
    {
        const double BesideDistance = 200;
        var ship = Sturdy(Hull(hullId));
        var kind = MortarAt(difficulty);
        var far = Meeting(ship, kind, ShipInput.None);
        var beside = far with { Targets = [Enemy.Start(kind, far.Ship.Motion.Position + new Vec2(0, BesideDistance))] };

        var lost = AfterFirstSalvo(beside, ship, ShipInput.None).Ship.Hull;

        Assert.True(lost < ship.HullPoints, "The ship lost nothing.");
        Assert.Equal(AfterFirstSalvo(far, ship, ShipInput.None).Ship.Hull, lost, 6);
    }

    /// <summary>A hull that outlasts any salvo, so that every hit counts.</summary>
    private static ShipParameters Sturdy(ShipParameters ship)
    {
        return ship with { HullPoints = 1000 };
    }

    /// <summary>The fight once the mortar's first salvo is lobbed and has burst.</summary>
    private static Fight AfterFirstSalvo(Fight fight, ShipParameters ship, ShipInput input)
    {
        var bursts = 0;
        for (var seconds = 0.0; seconds < SalvoSeconds && bursts < ((Enemy)fight.Targets[0]).Kind.Mortar!.Shots; seconds += Step)
        {
            var step = fight.Step(input, WeaponInput.None, ship, TestArenas.Open, Step);
            fight = step.Fight;
            bursts += step.Blasts.Count;
        }

        return fight;
    }
}
