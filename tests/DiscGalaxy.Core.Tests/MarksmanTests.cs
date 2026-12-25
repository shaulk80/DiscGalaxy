using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's Skarn marksman against the game's hulls, with the values of game/data (decision 0060).</summary>
public class MarksmanTests
{
    private const string Id = "skarn-marksman";

    private const string Weapon = "autocannon";

    public static TheoryData<string, Difficulty> HullsAndLevels()
    {
        return ScriptedFights.HullsAndLevels();
    }

    private static EnemyKind MarksmanAt(Difficulty difficulty)
    {
        return ScriptedFights.EnemyAt(Id, difficulty);
    }

    private static TeleportPart Teleport(EnemyKind kind)
    {
        return kind.Phases.Select(phase => phase.Teleport).OfType<TeleportPart>().Single();
    }

    private static SnipePart Snipe(EnemyKind kind)
    {
        return kind.Phases.Select(phase => phase.Snipe).OfType<SnipePart>().Single();
    }

    /// <summary>Staying still is no answer; each jump was marked, and each shot warned of.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void It_breaks_a_still_ship(string hullId, Difficulty difficulty)
    {
        var steps = ScriptedFights.Flown(Id, ScriptedFights.Hull(hullId), difficulty, 60, _ => ShipInput.None);

        var cues = steps.SelectMany(step => step.Cues).ToList();
        var jumps = cues.Count(cue => cue.Kind == CueKind.TeleportIn);
        Assert.Equal(FightOutcome.Lost, steps[^1].Fight.Outcome);
        Assert.True(jumps >= 3, $"Only {jumps} jumps.");
        Assert.InRange(cues.Count(cue => cue.Kind == CueKind.TeleportMark) - jumps, 0, 1);
        Assert.Equal(steps.Sum(step => step.Fired.Count(shot => shot.IsHostile)), cues.Count(cue => cue.Kind == CueKind.WindUp));
    }

    /// <summary>Owner's hand test: with a still ship in the middle of the view of 1280 x 720 px, at least half of each mark is in view.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void Its_marks_are_in_view_of_a_still_ship(Difficulty difficulty)
    {
        var ship = ScriptedFights.Hull("heavy");

        var steps = ScriptedFights.Flown(Id, ship, difficulty, 60, _ => ShipInput.None);

        var marks = steps.SelectMany(step => step.Cues).Where(cue => cue.Kind == CueKind.TeleportMark).ToList();
        Assert.NotEmpty(marks);
        Assert.All(marks, mark => Assert.True(Math.Abs(mark.Position.X) <= 640 && Math.Abs(mark.Position.Y) <= 360, $"The mark at {mark.Position} is out of view."));
    }

    /// <summary>First answer: dodge from side to side and shoot it from afar.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Strafing_and_shooting_it_breaks_it(string hullId, Difficulty difficulty)
    {
        const double Side = 1.2;
        var ship = ScriptedFights.Hull(hullId);

        var steps = ScriptedFights.Flown(Id, ship, difficulty, 60, fight => ScriptedFights.Facing(fight, ship) with { Strafe = (int)(fight.Seconds / Side) % 2 == 0 ? 1 : -1 }, fight => ScriptedFights.Lead(fight), Weapon);

        Assert.Equal(FightOutcome.Won, steps[^1].Fight.Outcome);
    }

    /// <summary>Second answer: fly at it and catch it while it recharges.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Every_hull_catches_it_while_it_recharges(string hullId, Difficulty difficulty)
    {
        const double Near = 350;
        var ship = ScriptedFights.Hull(hullId);

        var steps = ScriptedFights.Flown(Id, ship, difficulty, 30, fight => ScriptedFights.Facing(fight, ship) with { Thrust = 1 });

        var caught = steps.Select(step => step.Fight).Count(fight => ((Enemy)fight.Targets[0]).Mark is null && (fight.Targets[0].Position - fight.Ship.Motion.Position).Length < Near);
        Assert.True(caught * ScriptedFights.Step >= 1, $"Within {Near} px of it for {caught * ScriptedFights.Step:0.0} s only.");
    }

    /// <summary>From when its line stands still until the round arrives from its nearest spot, less a pilot's reaction, every hull has time for a dash, and the dash takes it out of the line.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Every_hull_can_dash_out_of_the_line_in_time(string hullId, Difficulty difficulty)
    {
        const double Reaction = 0.2;
        var ship = ScriptedFights.Hull(hullId);
        var kind = MarksmanAt(difficulty);

        var time = Snipe(kind).Steady + (Teleport(kind).VerticalDistance!.Value / kind.Gun!.RoundSpeed) - Reaction;

        Assert.True(time > ship.Dash.Seconds, $"The round arrives after {time:0.00} s, a dash takes {ship.Dash.Seconds:0.00} s.");
        Assert.True(ship.Dash.Speed * ship.Dash.Seconds > ship.HullShape.Reach, "A dash does not clear the line.");
    }

    /// <summary>Owner's hand test: lying still and raising the shield for each shot kept every ship unharmed. The second shot of a series now comes while the shield cools down.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Raising_the_shield_for_each_shot_is_no_longer_enough(string hullId, Difficulty difficulty)
    {
        var steps = ScriptedFights.Flown(Id, ScriptedFights.Hull(hullId), difficulty, 60, fight => ShipInput.None with { Shield = IsShotNear(fight) });

        Assert.Equal(FightOutcome.Lost, steps[^1].Fight.Outcome);
        Assert.Contains(steps.SelectMany(step => step.ShipHits), hit => hit.IsShielded);
    }

    private static bool IsShotNear(Fight fight)
    {
        const double Near = 300;
        return fight.HostileRounds.Any(round => (round.Position - fight.Ship.Motion.Position).Length < Near);
    }

    /// <summary>On the harder levels a missile makes it jump early; on every level those locked on it lose it as it lands.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, false)]
    [InlineData(Difficulty.Normal, true)]
    [InlineData(Difficulty.Hard, true)]
    public void It_gets_away_from_missiles_on_the_harder_levels_only(Difficulty difficulty, bool escapes)
    {
        var steps = ScriptedFights.Flown(Id, GameDataFiles.Ship(), difficulty, 60, _ => ShipInput.None, fight => ScriptedFights.Lead(fight), "missile");

        Assert.Equal(escapes, steps.Any(step => ((Enemy)step.Fight.Targets[0]).Phase.Jump.EscapedAt is not null));
        Assert.All(steps.Where(step => step.Cues.Any(cue => cue.Kind == CueKind.TeleportIn)), step => Assert.All(step.Fight.Missiles, missile => Assert.Null(missile.Target)));
    }

    /// <summary>The mark of a jump that is due, the time to leave the line and what a hit costs are the same at every level.</summary>
    [Fact]
    public void Harder_levels_jump_more_often_and_sooner_with_the_same_mark_and_damage()
    {
        var easy = MarksmanAt(Difficulty.Easy);
        var normal = MarksmanAt(Difficulty.Normal);
        var hard = MarksmanAt(Difficulty.Hard);

        Assert.All(new[] { normal, hard }, kind =>
        {
            Assert.Equal(easy.Gun! with { WindUp = kind.Gun!.WindUp }, kind.Gun);
            Assert.Equal(easy.Flight, kind.Flight);
            Assert.Equal(Snipe(easy), Snipe(kind));
            Assert.Equal(Teleport(easy) with { Recharge = Teleport(kind).Recharge, Series = Teleport(kind).Series, Evade = Teleport(kind).Evade }, Teleport(kind));
        });
        Assert.True(Teleport(easy).Recharge > Teleport(normal).Recharge && Teleport(normal).Recharge > Teleport(hard).Recharge);
        Assert.True(Teleport(easy).Series < Teleport(normal).Series && Teleport(normal).Series < Teleport(hard).Series);
        Assert.Null(Teleport(easy).Evade);
        Assert.True(Teleport(normal).Evade!.MissileReaction > Teleport(hard).Evade!.MissileReaction && Teleport(normal).Evade!.Cooldown > Teleport(hard).Evade!.Cooldown);
    }
}
