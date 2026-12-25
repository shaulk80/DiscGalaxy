using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's Skarn stalker against the game's hulls, with the values of game/data (decision 0059).</summary>
public class StalkerTests
{
    private const string Id = "skarn-stalker";

    private const string Weapon = "autocannon";

    public static TheoryData<string, Difficulty> HullsAndLevels()
    {
        return ScriptedFights.HullsAndLevels();
    }

    private static EnemyKind StalkerAt(Difficulty difficulty)
    {
        return ScriptedFights.EnemyAt(Id, difficulty);
    }

    /// <summary>Aims at the stalker while it is in plain sight.</summary>
    private static Vec2? InSight(Fight fight)
    {
        return fight.Targets[0].IsCloaked ? null : ScriptedFights.Lead(fight);
    }

    /// <summary>Staying still is no answer, and every attack was warned of in plain sight.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void It_breaks_a_still_ship(string hullId, Difficulty difficulty)
    {
        var steps = ScriptedFights.Flown(Id, ScriptedFights.Hull(hullId), difficulty, 60, _ => ShipInput.None);

        Assert.Equal(FightOutcome.Lost, steps[^1].Fight.Outcome);
        var strikes = steps.SelectMany(step => step.Cues).Where(cue => cue.Kind == CueKind.WindUp).ToList();
        Assert.True(strikes.Count >= 2, $"Only {strikes.Count} strikes.");
        Assert.All(steps, step => Assert.False(step.Fight.Targets[0].IsCloaked && step.Fight.Targets[0].WindUpFraction > 0));
    }

    /// <summary>First answer: turn and hit it in the glow and while it cannot cloak, dodging from side to side.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Strafing_and_shooting_it_in_plain_sight_breaks_it(string hullId, Difficulty difficulty)
    {
        const double Side = 1.2;
        var ship = ScriptedFights.Hull(hullId);

        var steps = ScriptedFights.Flown(Id, ship, difficulty, 60, fight => Turning(fight, ship) with { Strafe = (int)(fight.Seconds / Side) % 2 == 0 ? 1 : -1 }, InSight, Weapon);

        Assert.Equal(FightOutcome.Won, steps[^1].Fight.Outcome);
    }

    /// <summary>The nose follows the stalker only while it can be seen.</summary>
    private static ShipInput Turning(Fight fight, ShipParameters ship)
    {
        return fight.Targets[0].IsCloaked ? ShipInput.None : ScriptedFights.Facing(fight, ship);
    }

    /// <summary>Shooting all round while it is cloaked is no answer (owner's hand test): it breaks the cloak now and then, but the burst comes all the same.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Shooting_all_round_does_not_stop_its_attacks(string hullId, Difficulty difficulty)
    {
        const double Turning = 9;
        const double Reach = 300;
        var ship = ScriptedFights.Hull(hullId);
        Vec2? Spraying(Fight fight) => InSight(fight) ?? fight.Ship.Motion.Position + (Vec2.FromAngle(fight.Seconds * Turning) * Reach);

        var steps = ScriptedFights.Flown(Id, ship, difficulty, 60, _ => ShipInput.None, Spraying, Weapon);

        var gun = StalkerAt(difficulty).Gun!;
        Assert.True(ship.HullPoints - steps[^1].Fight.Ship.Hull >= gun.Shots * gun.Damage, "Not one whole burst hit.");
    }

    /// <summary>On the harder levels it gets away from missiles, and they lose it in its cloak; on Easy they follow it there.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, false)]
    [InlineData(Difficulty.Normal, true)]
    [InlineData(Difficulty.Hard, true)]
    public void It_shakes_missiles_off_on_the_harder_levels_only(Difficulty difficulty, bool shakes)
    {
        var steps = ScriptedFights.Flown(Id, GameDataFiles.Ship(), difficulty, 60, _ => ShipInput.None, InSight, "missile");

        var flying = steps.Zip(steps.Skip(1), (before, after) => new { Before = before.Fight, After = after.Fight });
        var shaken = flying.Count(step => step.After.Missiles.Count(missile => missile.Target is null) > step.Before.Missiles.Count(missile => missile.Target is null) && step.After.Targets[0].IsCloaked);
        Assert.Equal(shakes, shaken > 0);
    }

    /// <summary>
    /// The burst flies where the line stood still: from then until the first round arrives from the strike distance, less a
    /// pilot's reaction, every hull has time for a dash, and the dash takes it out of the line.
    /// </summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Every_hull_can_dash_out_of_the_line_in_time(string hullId, Difficulty difficulty)
    {
        const double Reaction = 0.2;
        var ship = ScriptedFights.Hull(hullId);
        var kind = StalkerAt(difficulty);
        var ambush = kind.Phases[0].Ambush!;

        var time = ambush.Steady + (ambush.StrikeDistance / kind.Gun!.RoundSpeed) - Reaction;

        Assert.True(time > ship.Dash.Seconds, $"The rounds arrive after {time:0.00} s, a dash takes {ship.Dash.Seconds:0.00} s.");
        Assert.True(ship.Dash.Speed * ship.Dash.Seconds > ship.HullShape.Reach, "A dash does not clear the line.");
    }

    /// <summary>What warns the pilot and what a hit costs is the same at every level: only how soon it can cloak again and how it gets away differ.</summary>
    [Fact]
    public void Only_how_it_uses_its_cloak_differs_by_level()
    {
        var easy = StalkerAt(Difficulty.Easy);
        var normal = StalkerAt(Difficulty.Normal);
        var hard = StalkerAt(Difficulty.Hard);

        Assert.All(new[] { normal, hard }, kind =>
        {
            Assert.Equal(easy.Gun, kind.Gun);
            Assert.Equal(easy.Flight, kind.Flight);
            Assert.Equal(easy.Phases, kind.Phases);
            Assert.Equal(easy.Cloak! with { Recover = kind.Cloak!.Recover, Evade = kind.Cloak.Evade }, kind.Cloak);
        });
        Assert.True(easy.Cloak!.Recover > normal.Cloak!.Recover && normal.Cloak.Recover > hard.Cloak!.Recover);
        Assert.Null(easy.Cloak.Evade);
        Assert.True(normal.Cloak.Evade!.MissileReaction > hard.Cloak.Evade!.MissileReaction && normal.Cloak.Evade.Cooldown > hard.Cloak.Evade.Cooldown);
    }
}
