using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the heavy hull (decision 0031), run headless by scripts/build.ps1: its sprite loads; the training fight
/// starts it with its own hull points and its starting weapons; with the mouse held off to the ship's side, the fixed
/// forward slot (slot 1) still fires along the nose, each round leaving its gun pod, and each asks for the heavy
/// cannon's sound. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class HeavyHullCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    /// <summary>The id of the heavy hull in game/data/hulls.json.</summary>
    private const string HeavyHull = "heavy";

    private const int WarmupFrames = 10;

    /// <summary>Frames of fire, 2.5 s: long enough for the fixed gun to fire at least twice.</summary>
    private const int FireFrames = 150;

    /// <summary>Pixels from the ship to the aim point, square to the nose.</summary>
    private const double AsideDistance = 300;

    /// <summary>Largest angle, in radians, between a new round's own flight and the nose.</summary>
    private const double NoseTolerance = 0.01;

    /// <summary>Pixels a round traced back over its first step may lie from its pod.</summary>
    private const double PodTolerance = 2;

    public override async void _Ready()
    {
        var passed = await RunSteps(CheckTools.AddGameViewport(this));
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Heavy hull check passed." : "Heavy hull check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var hull = DataFiles.LoadHulls().Value?.Find(HeavyHull);
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (hull is null || arena is null || fight is null)
        {
            return CheckTools.Report(false, $"No hull '{HeavyHull}' in the hull data, or {ArenaScenePath} did not load as an arena screen with a Fight node.");
        }

        var sprite = CheckTools.Report(ArtSprites.Sprite(HeavyHull) is not null, $"The sprite {ArtSprites.Path(HeavyHull)} loads.");
        arena.Setup(Loadout.Starting(hull), TrainingFight);
        var sounds = new SoundsAsked(fight);
        screen.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var fires = StartsAsTheHeavyHull(fight, hull) && await FixedGunFiresAlongTheNose(screen, fight, sounds);
        return sprite & fires;
    }

    private static bool StartsAsTheHeavyHull(FightNode fight, ShipParameters hull)
    {
        var slots = fight.State?.Armament.Slots ?? [];
        var weapons = slots.Select(slot => slot.Weapon.Id).ToList();
        var passed = fight.HullPoints == hull.HullPoints && weapons.SequenceEqual(hull.StartingWeapons) && slots.Count > 0 && slots[0].Hardpoint.Mount == MountKind.Fixed;
        return CheckTools.Report(passed, $"The fight starts with {fight.HullPoints} hull points (expected {hull.HullPoints}) and {string.Join(", ", weapons)}, slot 1 on a {(slots.Count > 0 ? slots[0].Hardpoint.Mount.ToString() : "missing")} mount.");
    }

    private async Task<bool> FixedGunFiresAlongTheNose(SubViewport screen, FightNode fight, SoundsAsked sounds)
    {
        var rounds = 0;
        var offNose = 0;
        var offPod = 0;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        for (var frame = 0; frame < FireFrames; frame++)
        {
            await CheckTools.AimAt(this, screen, () => Aside(fight.State!.Ship.Motion), 1);
            var state = fight.State!;
            foreach (var round in state.Rounds.Where(round => IsNew(state, round)))
            {
                rounds++;
                offNose += AlongTheNose(state.Ship.Motion, round) ? 0 : 1;
                offPod += FromThePod(state, round) ? 0 : 1;
            }
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var passed = CheckTools.Report(rounds >= 2 && offNose == 0 && offPod == 0, $"Mouse off to the side, slot 1 held: {rounds} rounds, {offNose} not along the nose, {offPod} not from the fixed pod.");
        return passed & sounds.Report("the fixed gun", FightSounds.HeavyCannon);
    }

    /// <summary>A point square to the nose, on the ship's right.</summary>
    private static Vec2 Aside(ShipState ship)
    {
        return ship.Position + (Vec2.FromAngle(ship.Heading + (System.Math.PI / 2)) * AsideDistance);
    }

    /// <summary>The round was fired in the last step: one step less than its whole flight is left.</summary>
    private static bool IsNew(Fight fight, Round round)
    {
        var step = 1.0 / Engine.PhysicsTicksPerSecond;
        var lifetime = fight.Armament.Slots[0].Weapon.Cannon?.RoundSeconds ?? 0;
        return round.SecondsLeft >= lifetime - (1.5 * step);
    }

    /// <summary>The round's own flight, the ship's velocity taken out, points along the nose.</summary>
    private static bool AlongTheNose(ShipState ship, Round round)
    {
        var own = round.Velocity - ship.Velocity;
        var nose = Vec2.FromAngle(ship.Heading);
        var dot = own.Dot(nose);
        return dot > 0 && System.Math.Abs(System.Math.Atan2(own.Cross(nose), dot)) < NoseTolerance;
    }

    /// <summary>The round, traced back over its first step, starts at slot 1's pod.</summary>
    private static bool FromThePod(Fight fight, Round round)
    {
        var step = 1.0 / Engine.PhysicsTicksPerSecond;
        var pod = fight.Armament.Slots[0].Hardpoint.Muzzle(fight.Ship.Motion, Vec2.Zero).Position;
        return ((round.Position - (round.Velocity * step)) - pod).Length < PodTolerance;
    }
}
