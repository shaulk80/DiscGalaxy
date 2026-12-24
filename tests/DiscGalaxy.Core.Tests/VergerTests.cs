using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's Choir verger against the game's hulls, with the values of game/data (decision 0058).</summary>
public class VergerTests
{
    private const double Step = 1.0 / 60;

    private const string Id = "choir-verger";

    /// <summary>Seconds a pilot needs to see that the line stays where it is before the ship starts aside.</summary>
    private const double Reaction = 0.2;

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

    private static EnemyKind VergerAt(Difficulty difficulty)
    {
        return GameDataFiles.Enemies().At(difficulty).Value!.Find(Id)!;
    }

    /// <summary>The verger's own fight for some seconds, with the ship holding its fire; gives every step.</summary>
    /// <param name="start">Where the ship lies at first; the middle of the arena when left out.</param>
    private static List<FightStep> Flown(ShipParameters ship, Difficulty difficulty, double seconds, Func<Fight, ShipInput> input, Vec2 start = default)
    {
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == Id);
        var arena = GameDataFiles.Arena();
        var fight = Fight.Start(ship, [GameDataFiles.Weapons().Weapons[0]], plan.Targets(arena, GameDataFiles.Enemies().At(difficulty).Value!).Value!);
        fight = fight with { Ship = fight.Ship with { Motion = fight.Ship.Motion with { Position = start } } };
        var steps = new List<FightStep>();
        while (fight.Seconds < seconds && fight.Outcome is null)
        {
            steps.Add(fight.Step(input(fight), WeaponInput.None, ship, arena, Step));
            fight = steps[^1].Fight;
        }

        return steps;
    }

    /// <summary>Staying still is no answer, and the way back hurts it too: more hits than throws.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void It_breaks_a_still_ship_and_hits_it_on_the_way_back_too(string hullId, Difficulty difficulty)
    {
        var steps = Flown(Hull(hullId), difficulty, 60, _ => ShipInput.None);

        var fight = steps[^1].Fight;
        Assert.Equal(FightOutcome.Lost, fight.Outcome);
        Assert.Equal(ShipAttack.Branch, Assert.Single(fight.Damage.Entries).Source.Attack);
        Assert.True(steps.Sum(step => step.ShipHits.Count) > steps.Sum(step => step.Fired.Count), "Its way back never hit.");
    }

    /// <summary>
    /// The answer: every hull, from rest, can get out of the path in the time from the moment the line stands still to the
    /// moment the branch arrives at the distance the verger holds: with its side engines alone, or the heavy one with a dash.
    /// </summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Every_hull_can_leave_the_line_in_time(string hullId, Difficulty difficulty)
    {
        var ship = Hull(hullId);
        var dash = ship.Dash.Speed * ship.Dash.Seconds;
        var kind = VergerAt(difficulty);
        var thrower = kind.Thrower!;
        var time = thrower.Steady + thrower.SecondsTo(kind.Phases[0].Throw!.Distance - kind.HullShape.Reach) - Reaction;
        var needed = thrower.Radius + ship.HullShape.Reach;

        var slide = ship.StrafeAcceleration * time * time / 2;
        Assert.True(slide > needed || (hullId == "heavy" && dash > needed), $"{hullId} slides {slide:0} px and dashes {dash:0} px of {needed:0}.");
        Assert.True(time > ship.Dash.Seconds, "There is no time for the dash.");
    }

    /// <summary>The time from throw to throw the decision asks for; the flight of about 2 s is within it.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, 4.5)]
    [InlineData(Difficulty.Normal, 3.5)]
    [InlineData(Difficulty.Hard, 2.8)]
    public void It_throws_as_often_as_its_level_asks(Difficulty difficulty, double seconds)
    {
        var ship = GameDataFiles.Ship() with { HullPoints = 10_000 };
        var throws = Flown(ship, difficulty, 40, _ => ShipInput.None).Where(step => step.Fired.Count > 0).Select(step => step.Fight.Seconds).ToList();

        var between = throws.Zip(throws.Skip(1), (first, second) => second - first).ToList();
        Assert.True(between.Count >= 5, $"Only {between.Count + 1} throws.");
        Assert.InRange(between.Average(), seconds - 0.15, seconds + 0.15);
    }

    /// <summary>Staying right behind it is no answer (owner's hand test: it only fled, and never threw again).</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void It_keeps_throwing_at_a_ship_that_stays_at_point_blank(string hullId, Difficulty difficulty)
    {
        const double Seconds = 40;
        var ship = Hull(hullId) with { HullPoints = 10_000 };
        var cycle = VergerAt(difficulty).Thrower!;

        var throws = Flown(ship, difficulty, Seconds, fight => Chasing(fight, ship)).Count(step => step.Fired.Count > 0);

        Assert.True(throws >= Seconds / (2 * (cycle.Cooldown + cycle.WindUp)), $"Only {throws} throws.");
    }

    /// <summary>
    /// A ship that lies still beside an asteroid gets no throw that meets the asteroid first (owner's hand test: the rim of
    /// the branch caught on it), and the asteroid does not keep the verger from throwing.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Its_branch_does_not_catch_on_the_asteroid_a_still_ship_lies_beside(int eighth)
    {
        var ship = GameDataFiles.Ship() with { HullPoints = 10_000 };
        var rock = GameDataFiles.Arena().Asteroids[0].Shape;
        var beside = rock.Center + (Vec2.FromAngle(eighth * Math.PI / 4) * (rock.Radius + ship.HullShape.Reach));

        var steps = Flown(ship, Difficulty.Normal, 40, _ => ShipInput.None, beside);

        var throws = steps.Index().Where(step => step.Item.Fired.Count > 0).Select(step => step.Index).ToList();
        Assert.True(throws.Count >= 5, $"Only {throws.Count} throws.");
        Assert.All(throws, start => Assert.False(MeetsRockFirst(steps.Skip(start + 1)), $"The throw at {steps[start].Fight.Seconds:0.0} s met an asteroid."));
    }

    /// <summary>True when the branch thrown before these steps meets an asteroid before the ship.</summary>
    private static bool MeetsRockFirst(IEnumerable<FightStep> steps)
    {
        var first = steps.FirstOrDefault(step => step.ShipHits.Count > 0 || step.Hits.Count > 0);
        return first is { ShipHits.Count: 0 };
    }

    /// <summary>Nose on the verger, thrusting to stay about 150 px from it.</summary>
    private static ShipInput Chasing(Fight fight, ShipParameters ship)
    {
        const double Hold = 150;
        const double MaxClosing = 200;
        var motion = fight.Ship.Motion;
        var verger = (Enemy)fight.Targets[0];
        var toVerger = verger.Position - motion.Position;
        var closing = (motion.Velocity - verger.Velocity).Dot(toVerger) / toVerger.Length;
        var follows = toVerger.Length > Hold && closing < MaxClosing;
        return Facing(fight, ship) with
        {
            Thrust = follows ? 1 : 0,
            Brake = follows ? 0 : 1,
        };
    }

    /// <summary>Turning its nose onto the verger.</summary>
    private static ShipInput Facing(Fight fight, ShipParameters ship)
    {
        var motion = fight.Ship.Motion;
        var gap = Math.IEEERemainder((fight.Targets[0].Position - motion.Position).Angle - motion.Heading, Math.Tau);
        return ShipInput.None with { Turn = Math.Clamp(gap / (ship.TurnRate * Step), -1, 1) };
    }

    /// <summary>
    /// The guard's point (decision 0058): a pilot who lies still and shoots at it all the time loses, most of all by its own
    /// rounds and the branch.
    /// </summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Lying_still_and_shooting_loses(string hullId, Difficulty difficulty)
    {
        var fight = Shooting(Hull(hullId), "autocannon", difficulty, 60, _ => ShipInput.None, _ => true);

        Assert.Equal(FightOutcome.Lost, fight.Outcome);
        Assert.Contains(fight.Damage.Entries, entry => entry.Source.Attack == ShipAttack.OwnRounds);
    }

    /// <summary>The answer: strafe from side to side and shoot only while the branch is out and not in the way; hardly a round comes back.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Shooting_past_the_thrown_branch_breaks_it(string hullId, Difficulty difficulty)
    {
        const double Side = 1.2;
        var ship = Hull(hullId);
        var fight = Shooting(ship, "autocannon", difficulty, 90, state => Facing(state, ship) with { Strafe = (int)(state.Seconds / Side) % 2 == 0 ? 1 : -1 }, IsOpen);

        Assert.Equal(FightOutcome.Won, fight.Outcome);
    }

    /// <summary>One missile after another from far off does not keep it away, however often it turns its branch to them: it comes in and throws.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void Missiles_do_not_hold_it_off(Difficulty difficulty)
    {
        var fight = Shooting(GameDataFiles.Ship(), "missile", difficulty, 30, _ => ShipInput.None, _ => true, new Vec2(-500, 200));

        Assert.Equal(FightOutcome.Lost, fight.Outcome);
    }

    [Fact]
    public void It_reacts_to_missiles_on_the_harder_levels_only()
    {
        double? Reaction(Difficulty difficulty) => VergerAt(difficulty).Phases[0].Throw!.MissileReaction;

        Assert.Null(Reaction(Difficulty.Easy));
        Assert.True(Reaction(Difficulty.Hard) < Reaction(Difficulty.Normal));
    }

    /// <summary>The verger's fight with one of the hull's starting weapons, the others silent, aimed where the verger will be.</summary>
    /// <param name="start">Where the ship lies at first; the middle of the arena when left out.</param>
    private static Fight Shooting(ShipParameters ship, string weaponId, Difficulty difficulty, double seconds, Func<Fight, ShipInput> input, Func<Fight, bool> fires, Vec2 start = default)
    {
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == Id);
        var arena = GameDataFiles.Arena();
        var weapons = GameDataFiles.Weapons().Arm(ship, ship.StartingWeapons).Value!;
        var fight = Fight.Start(ship, weapons, plan.Targets(arena, GameDataFiles.Enemies().At(difficulty).Value!).Value!)
            .SelectSlot(weapons.Index().First(weapon => weapon.Item.Id == weaponId).Index);
        fight = fight with { Ship = fight.Ship with { Motion = fight.Ship.Motion with { Position = start } } };
        while (fight.Seconds < seconds && fight.Outcome is null)
        {
            fight = fight.Step(input(fight), new WeaponInput(fires(fight), Lead(fight)), ship, arena, Step).Fight;
        }

        return fight;
    }

    private static bool IsOpen(Fight fight)
    {
        const double Margin = 20;
        var line = new Segment(fight.Ship.Motion.Position, fight.Targets[0].Position);
        return fight.HostileBranches.Count > 0
            && BranchScreen.Of(fight.Targets, fight.HostileBranches).All(branch => (branch with { Shape = branch.Shape with { Radius = branch.Shape.Radius + Margin } }).MeetsAt(line) is null);
    }

    /// <summary>Where a round of the autocannon meets the verger when both fly straight on.</summary>
    private static Vec2 Lead(Fight fight)
    {
        const double RoundSpeed = 1100;
        var target = fight.Targets[0];
        var drift = target.Velocity - fight.Ship.Motion.Velocity;
        var aim = target.Position;
        // The flight time depends on how far away the meeting point is, so each round corrects the last.
        for (var round = 0; round < 4; round++)
        {
            aim = target.Position + (drift * ((aim - fight.Ship.Motion.Position).Length / RoundSpeed));
        }

        return aim;
    }

    /// <summary>What warns the pilot and what a hit costs is the same at every level: of the throw, only the time between throws differs.</summary>
    [Theory]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void Only_the_time_between_throws_differs_by_level(Difficulty difficulty)
    {
        var easy = VergerAt(Difficulty.Easy).Thrower!;
        var thrower = VergerAt(difficulty).Thrower!;

        Assert.Equal(easy with { Cooldown = thrower.Cooldown }, thrower);
        Assert.True(thrower.Cooldown < easy.Cooldown);
    }
}
