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
    /// <summary>The id of the heavy hull in game/data/hulls.json.</summary>
    private const string HeavyHull = "heavy";

    /// <summary>The id in game/data/sounds.json the siege cannon names in game/data/weapons.json.</summary>
    private const string HeavyCannonSound = "heavy-cannon";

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
        var check = await HullCheckFight.Start(this, screen, HeavyHull);
        if (check is null)
        {
            return false;
        }

        var fires = check.StartsAsTheHull() && SlotOneIsFixed(check.Fight) && await FixedGunFiresAlongTheNose(screen, check);
        return check.SpriteLoads & fires;
    }

    private static bool SlotOneIsFixed(FightNode fight)
    {
        var slots = fight.State?.Armament.Slots ?? [];
        var mount = slots.Count > 0 ? slots[0].Hardpoint.Mount.ToString() : "missing";
        return CheckTools.Report(slots.Count > 0 && slots[0].Hardpoint.Mount == MountKind.Fixed, $"Slot 1 is on a {mount} mount (expected Fixed).");
    }

    private async Task<bool> FixedGunFiresAlongTheNose(SubViewport screen, HullCheckFight check)
    {
        var fight = check.Fight;
        var rounds = 0;
        var offNose = 0;
        var offPod = 0;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        for (var frame = 0; frame < FireFrames; frame++)
        {
            await CheckTools.AimAt(this, screen, () => Aside(fight.State!.Ship.Motion), 1);
            var state = fight.State!;
            foreach (var round in state.Rounds.Where(round => HullCheckFight.IsNew(state, round, 0)))
            {
                rounds++;
                offNose += AlongTheNose(state.Ship.Motion, round) ? 0 : 1;
                offPod += HullCheckFight.FromThePod(state, round, 0, PodTolerance) ? 0 : 1;
            }
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var passed = CheckTools.Report(rounds >= 2 && offNose == 0 && offPod == 0, $"Mouse off to the side, slot 1 held: {rounds} rounds, {offNose} not along the nose, {offPod} not from the fixed pod.");
        return passed & check.Sounds.Report("the fixed gun", HeavyCannonSound);
    }

    /// <summary>A point square to the nose, on the ship's right.</summary>
    private static Vec2 Aside(ShipState ship)
    {
        return ship.Position + (Vec2.FromAngle(ship.Heading + (System.Math.PI / 2)) * AsideDistance);
    }

    /// <summary>The round's own flight, the ship's velocity taken out, points along the nose.</summary>
    private static bool AlongTheNose(ShipState ship, Round round)
    {
        var own = round.Velocity - ship.Velocity;
        var nose = Vec2.FromAngle(ship.Heading);
        var dot = own.Dot(nose);
        return dot > 0 && System.Math.Abs(System.Math.Atan2(own.Cross(nose), dot)) < NoseTolerance;
    }
}
