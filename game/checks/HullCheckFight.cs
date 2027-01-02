using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// The training fight, or another, flown with one hull of game/data/hulls.json and its starting weapons or others, for the checks
/// of a hull or a weapon (HeavyHullCheck, FastHullCheck, SwarmMissileCheck, MissileReactionCheck, ShieldReactionCheck, TurnTakingCheck, MineAvoidanceCheck): it loads the hull and the arena, starts
/// the fight in the check's viewport, collects the sounds its steps ask for, and tells a round fired in the last step
/// and where a slot fires from.
/// </summary>
public sealed class HullCheckFight
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    private const int WarmupFrames = 10;

    private HullCheckFight(ShipParameters hull, FightNode fight, SoundsAsked sounds, bool spriteLoads)
    {
        Hull = hull;
        Fight = fight;
        Sounds = sounds;
        SpriteLoads = spriteLoads;
    }

    public ShipParameters Hull { get; }

    public FightNode Fight { get; }

    public SoundsAsked Sounds { get; }

    /// <summary>The hull's sprite loaded (reported when the fight started).</summary>
    public bool SpriteLoads { get; }

    /// <summary>
    /// Reports whether the hull's sprite loads, then starts the fight with the hull and waits for it to
    /// settle; null, reported, when the hull or the arena scene is missing.
    /// </summary>
    /// <param name="weapons">One weapon id per slot; left out, the hull's starting weapons.</param>
    /// <param name="fightId">The fight's id in game/data/fights.json; left out, the training fight.</param>
    /// <param name="difficulty">The level of its enemies.</param>
    public static async Task<HullCheckFight?> Start(Node host, SubViewport screen, string hullId, IReadOnlyList<string>? weapons = null, string fightId = TrainingFight, Difficulty difficulty = Difficulty.Easy)
    {
        var hull = DataFiles.LoadHulls().Value?.Find(hullId);
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (hull is null || arena is null || fight is null)
        {
            CheckTools.Report(false, $"No hull '{hullId}' in the hull data, or {ArenaScenePath} did not load as an arena screen with a Fight node.");
            return null;
        }

        var sprite = CheckTools.Report(ArtSprites.Sprite(hullId) is not null, $"The sprite {ArtSprites.Path(hullId)} loads.");
        var loadout = weapons is null ? Loadout.Starting(hull) : new Loadout(hull.Id, weapons);
        arena.Setup(loadout, fightId, difficulty: difficulty);
        var sounds = new SoundsAsked(fight);
        screen.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(host, WarmupFrames);
        return new HullCheckFight(hull, fight, sounds, sprite);
    }

    /// <summary>Reports whether the fight started with the hull's own hull points and starting weapons.</summary>
    public bool StartsAsTheHull()
    {
        var slots = Fight.State?.Armament.Slots ?? [];
        var weapons = slots.Select(slot => slot.Weapon.Id).ToList();
        var passed = Fight.HullPoints == Hull.HullPoints && weapons.SequenceEqual(Hull.StartingWeapons);
        return CheckTools.Report(passed, $"The fight starts with {Fight.HullPoints} hull points (expected {Hull.HullPoints}) and {string.Join(", ", weapons)}.");
    }

    /// <summary>The round was fired in the last step by the slot's cannon: one step less than its whole flight is left.</summary>
    public static bool IsNew(Fight fight, Round round, int slot)
    {
        var lifetime = fight.Armament.Slots[slot].Weapon.Cannon?.RoundSeconds ?? 0;
        return round.SecondsLeft >= lifetime - (1.5 * Step);
    }

    /// <summary>The round, traced back over its first step, starts within the tolerance of the slot's pod.</summary>
    public static bool FromThePod(Fight fight, Round round, int slot, double tolerance)
    {
        return ((round.Position - (round.Velocity * Step)) - Pod(fight, slot)).Length < tolerance;
    }

    /// <summary>Where the slot's gun pod is now.</summary>
    public static Vec2 Pod(Fight fight, int slot)
    {
        return fight.Armament.Slots[slot].Hardpoint.Muzzle(fight.Ship.Motion, Vec2.Zero).Position;
    }

    private static double Step => 1.0 / Engine.PhysicsTicksPerSecond;
}
