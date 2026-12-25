using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Fights of the game's data flown by scripted pilots, for the tests of its enemies.</summary>
public static class ScriptedFights
{
    public const double Step = 1.0 / 60;

    /// <summary>Every hull of the game at every difficulty level.</summary>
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

    public static ShipParameters Hull(string id)
    {
        return GameDataFiles.Hulls().Hulls.Single(hull => hull.Id == id);
    }

    /// <summary>The enemy with its values at the level.</summary>
    public static EnemyKind EnemyAt(string id, Difficulty difficulty)
    {
        return GameDataFiles.Enemies().At(difficulty).Value!.Find(id)!;
    }

    /// <summary>The fight of that id for some seconds or until it is decided, with one of the hull's starting weapons, the others silent; gives every step.</summary>
    /// <param name="input">How the pilot flies, from the fight as it stands.</param>
    /// <param name="aim">Where the pilot shoots, from the fight as it stands; null while the fire is held, or altogether.</param>
    /// <param name="weaponId">The weapon the pilot shoots with; left out, the first slot's.</param>
    /// <param name="start">Where the ship lies at first; the middle of the arena when left out.</param>
    public static List<FightStep> Flown(string fightId, ShipParameters ship, Difficulty difficulty, double seconds, Func<Fight, ShipInput> input, Func<Fight, Vec2?>? aim = null, string? weaponId = null, Vec2 start = default)
    {
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == fightId);
        var arena = GameDataFiles.Arena();
        var weapons = GameDataFiles.Weapons().Arm(ship, ship.StartingWeapons).Value!;
        var slot = weaponId is null ? 0 : weapons.Index().First(weapon => weapon.Item.Id == weaponId).Index;
        var fight = Fight.Start(ship, weapons, plan.Targets(arena, GameDataFiles.Enemies().At(difficulty).Value!).Value!).SelectSlot(slot);
        fight = fight with { Ship = fight.Ship with { Motion = fight.Ship.Motion with { Position = start } } };
        var steps = new List<FightStep>();
        while (fight.Seconds < seconds && fight.Outcome is null)
        {
            var weapon = aim?.Invoke(fight) is { } point ? new WeaponInput(true, point) : WeaponInput.None;
            steps.Add(fight.Step(input(fight), weapon, ship, arena, Step));
            fight = steps[^1].Fight;
        }

        return steps;
    }

    /// <summary>Turning the nose onto the first target.</summary>
    public static ShipInput Facing(Fight fight, ShipParameters ship)
    {
        var motion = fight.Ship.Motion;
        var gap = Math.IEEERemainder((fight.Targets[0].Position - motion.Position).Angle - motion.Heading, Math.Tau);
        return ShipInput.None with { Turn = Math.Clamp(gap / (ship.TurnRate * Step), -1, 1) };
    }

    /// <summary>Where a round of the autocannon meets the first target when both fly straight on.</summary>
    public static Vec2 Lead(Fight fight)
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
}
