using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Proof that moving an enemy to phases does not change its feel (decision 0041): its fight of game/data/fights.json is
/// flown twice side by side, once with the enemy as game/data builds it from phases and once with its old behavior and
/// the values that had, for a minute at 60 steps a second with the game's ship and arena. The ship's guns are silent and
/// its hull is too large to lose. The enemies must move and shoot exactly alike in every step. The old behaviors are
/// deleted once all three enemies pass (M9 task 3).
/// </summary>
public class SameFlightTests
{
    private const double Step = 1.0 / 60;

    private const int Steps = 60 * 60;

    /// <summary>The gunship's old "standoff" object, as it was in enemies.json before decision 0041.</summary>
    private static readonly StandoffBehavior OldStandoff = new(FireCone: 0.08, KeepDistance: 550, Clearance: 60);

    /// <summary>The pirate's old "passes" object, as it was in enemies.json before M9 task 2.</summary>
    private static readonly PassBehavior OldPasses = new(
        FireCone: 0.15,
        PassDistance: 650,
        BreakDistance: 300,
        RegroupDistance: 450,
        ArriveRadius: 150,
        Spacing: 100,
        Clearance: 60,
        PhaseSeconds: 4);

    /// <summary>The raider's old "raid" object, as it was in enemies.json before M9 task 3.</summary>
    private static readonly RaidBehavior OldRaid = new(
        HoldDistance: 850,
        HoldSeconds: 2.5,
        RushRange: 1100,
        SignalSeconds: 1,
        RunSeconds: 3,
        RushSeconds: 8,
        LoseSeconds: 0.5,
        RegroupSeconds: 0.8,
        StrikeRadius: 85,
        StrikeDamage: 20,
        Clearance: 60);

    /// <summary>
    /// Each enemy alone, and the war party, where they also keep their goals off each other.
    /// </summary>
    /// <param name="fewestShots">So many shots and strikes at least, so the comparison covers the attacks too.</param>
    [Theory]
    [InlineData("brakk-gunship", ShipFlight.Still, 10)]
    [InlineData("brakk-gunship", ShipFlight.Circle, 10)]
    [InlineData("brakk-gunship", ShipFlight.Flee, 4)]
    [InlineData("pirate-swarm", ShipFlight.Still, 50)]
    [InlineData("pirate-swarm", ShipFlight.Circle, 20)]
    [InlineData("pirate-swarm", ShipFlight.Flee, 10)]
    [InlineData("rustborn-raider", ShipFlight.Still, 6)]
    [InlineData("rustborn-raider", ShipFlight.Circle, 6)]
    [InlineData("rustborn-raider", ShipFlight.Flee, 4)]
    [InlineData("rustborn-raider", ShipFlight.FleeWithAfterburner, 3)]
    [InlineData("war-party", ShipFlight.Still, 30)]
    [InlineData("war-party", ShipFlight.Circle, 20)]
    [InlineData("war-party", ShipFlight.Flee, 10)]
    public void Enemies_built_from_phases_fly_and_shoot_as_the_old_ones(string fightId, ShipFlight flight, int fewestShots)
    {
        var shots = FlySideBySide(fightId, flight);

        Assert.True(shots >= fewestShots, $"{shots} shots in a minute");
    }

    /// <summary>The enemy kind of game/data with its old behavior in place of its phases.</summary>
    private static EnemyKind Old(EnemyKind kind)
    {
        return kind.Id switch
        {
            "brakk-gunship" => kind with { Phases = null, Standoff = OldStandoff },
            "pirate" => kind with { Phases = null, Passes = OldPasses },
            "rustborn-raider" => kind with { Phases = null, Raid = OldRaid },
            _ => kind,
        };
    }

    /// <summary>Flies both fights and compares them after each step; the shots the enemies fired.</summary>
    private static int FlySideBySide(string fightId, ShipFlight flight)
    {
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var enemies = GameDataFiles.Fights().Find(fightId).Targets(arena, GameDataFiles.Enemies()).Value!.Cast<Enemy>().ToList();
        Assert.All(enemies, enemy => Assert.NotNull(enemy.Kind.Phases));
        Assert.All(enemies, enemy => Assert.Null(Old(enemy.Kind).Phases));
        var newFight = Fight.Start(ship, [], [.. enemies]);
        var oldFight = Fight.Start(ship, [], [.. enemies.Select(enemy => (ITarget)(enemy with { Kind = Old(enemy.Kind) }))]);
        var shots = 0;
        for (var step = 0; step < Steps; step++)
        {
            var newStep = Flown(newFight, flight, ship, arena);
            var oldStep = Flown(oldFight, flight, ship, arena);
            newFight = newStep.Fight;
            oldFight = oldStep.Fight;
            shots += newStep.Fired.Count + newStep.Strikers.Count;

            Assert.Equal(oldStep.Strikers, newStep.Strikers);
            Assert.Equal(oldFight.Targets.Select(Seen), newFight.Targets.Select(Seen));
            Assert.Equal(oldFight.HostileRounds.Select(Unsigned), newFight.HostileRounds.Select(Unsigned));
            Assert.Equal(oldFight.Ship.Motion, newFight.Ship.Motion);
            Assert.Equal(oldFight.Ship.Hull, newFight.Ship.Hull);
        }

        return shots;
    }

    private static FightStep Flown(Fight fight, ShipFlight flight, ShipParameters ship, ArenaLayout arena)
    {
        var input = ShipFlights.Input(flight, fight.Ship.Motion, fight.Targets[0].Position, arena);
        return fight.Step(input, WeaponInput.None, ship, arena, Step);
    }

    /// <summary>What the player sees of an enemy, without its kind and the state of its behavior, which differ between the two.</summary>
    private static SeenEnemy Seen(ITarget target)
    {
        var enemy = (Enemy)target;
        return new SeenEnemy(enemy.Motion, enemy.Gun, enemy.WindUpFraction, enemy.Hull);
    }

    /// <summary>The round without its source, which names the enemy's kind.</summary>
    private static Round Unsigned(Round round)
    {
        return round with { Source = null };
    }

    private sealed record SeenEnemy(ShipState Motion, GunState Gun, double Glow, double Hull);
}
