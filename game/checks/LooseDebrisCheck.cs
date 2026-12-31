using System;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the loose debris (decision 0069), run headless by scripts/build.ps1: the training fight in the debris
/// field, its drones taken out. The ship flies into the smallest and the largest light piece: each flies off, is
/// drawn where the fight has it, and the ship keeps most of its speed. The smallest and the largest heavy piece nearly stop it and drift off.
/// W held against the end of a container swings it round. In the verger's fight, its thrown branch sweeps a piece aside and flies on. Then the ship, at rest, holds fire on a piece with
/// the mouse on it, which is knocked away. With "-- --shots=&lt;folder&gt;" it saves the screen before and after each. Exit code 0 on
/// success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class LooseDebrisCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    private const string VergerFight = "choir-verger";

    private const string DebrisField = "debris-field";

    /// <summary>Pixels from where the branch is thrown to the piece on its way.</summary>
    private const double ThrowDistance = 150;

    private const int SweepFrames = 30;

    private const int WarmupFrames = 10;

    private const int FlyFrames = 40;

    private const int FireFrames = 60;

    private const int PushFrames = 150;

    /// <summary>Degrees a container turns at least when the ship thrusts against its end.</summary>
    private const double LeastTurn = 30;

    private const string LongKind = "debris-container";

    private const double Speed = 400;

    /// <summary>Pixels between the ship's hull and the piece it flies at or shoots at, at the start.</summary>
    private const double Distance = 60;

    /// <summary>A piece that was hit is at least this far from where it lay.</summary>
    private const double LeastMove = 30;

    /// <summary>A heavy piece the ship flew into is at least this far from where it lay.</summary>
    private const double LeastHeavyMove = 8;

    /// <summary>Share of its speed the ship keeps at least when it bumps a light piece, flight assist's drag included.</summary>
    private const double LeastSpeedKept = 0.5;

    /// <summary>Share of its speed the ship keeps at most when it bumps a heavy piece, forward or back.</summary>
    private const double MostSpeedKept = 0.3;

    public override async void _Ready()
    {
        var screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps(screen);
        CheckTools.CloseViewport(screen);
        passed &= await ABranchSweepsAPieceAside(CheckTools.AddGameViewport(this));
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        CheckTools.SetHeld(Key.W, false);
        GD.Print(passed ? "Loose debris check passed." : "Loose debris check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        if (await Opened(screen, TrainingFight) is not { } opened)
        {
            return false;
        }

        var (fight, field, state) = opened;
        var layer = field.Loose;
        fight.Change(started => started with { Targets = [] });
        var bySize = state.Loose.Index().OrderBy(piece => piece.Item.Radius).ToLookup(piece => piece.Item.IsHeavy, piece => piece.Index);
        var light = bySize[false].ToList();
        var heavy = bySize[true].ToList();
        if (light.Count == 0 || heavy.Count == 0)
        {
            return CheckTools.Report(false, $"The arena '{DebrisField}' has {light.Count} light and {heavy.Count} heavy pieces of loose debris.");
        }

        var passed = await FlownInto(fight, layer, screen, light[0], "small");
        passed &= await FlownInto(fight, layer, screen, light[^1], "large");
        passed &= await FlownInto(fight, layer, screen, heavy[0], "heavy-small");
        passed &= await FlownInto(fight, layer, screen, heavy[^1], "heavy-large");
        passed &= await PushedAtItsEnd(fight, layer, screen, heavy.Find(index => state.Loose[index].Kind.Id == LongKind));
        passed &= await Shot(fight, layer, screen, light[light.Count / 2]);
        return passed;
    }

    /// <summary>The fight running in the debris field; null, reported, when it cannot be shown or has no loose debris.</summary>
    private async Task<(FightNode Fight, ArenaField Field, Fight State)?> Opened(SubViewport screen, string fightId)
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || fight is null)
        {
            CheckTools.Report(false, $"{ArenaScenePath} did not load as an arena screen with a Fight node.");
            return null;
        }

        arena.Setup(null, fightId, arenaId: DebrisField);
        screen.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var field = ArenaNodes.Find(arena).Value?.Field;
        if (field is null || fight.State is not { Loose.Count: > 0 } state)
        {
            CheckTools.Report(false, $"The arena '{DebrisField}' has no loose debris.");
            return null;
        }

        return (fight, field, state);
    }

    private async Task<bool> ABranchSweepsAPieceAside(SubViewport screen)
    {
        if (await Opened(screen, VergerFight) is not { } opened)
        {
            return false;
        }

        var (fight, field, state) = opened;
        if (field.Layout is not { } layout || state.Targets is not [Enemy { Kind.Thrower: { } thrower } verger])
        {
            return CheckTools.Report(false, $"The {VergerFight} fight must hold one enemy with a thrower.");
        }

        // The piece with the most room around it: the branch turns back at an obstacle and at the wall.
        var index = state.Loose.Index().Where(piece => !piece.Item.IsHeavy).MaxBy(piece => RoomAt(piece.Item.Position, layout)).Index;
        var start = state.Loose[index].Position;
        fight.Place(new ShipState(start + new Vec2(0, 2 * ThrowDistance), Vec2.Zero, 0));
        var branch = HostileBranch.Thrown(start - new Vec2(ThrowDistance, 0), new Vec2(1, 0), thrower, new DamageSource(RosterShip.Enemy, verger.Kind, ShipAttack.Branch)) with { Shooter = 0 };
        fight.Change(before => before with { HostileBranches = [branch] });
        await Shoot(screen, "loose-branch-before");
        await CheckTools.WaitPhysicsFrames(this, SweepFrames);
        await Shoot(screen, "loose-branch-after");
        var flies = fight.State!.HostileBranches is [{ Leg: BranchLeg.Out } thrown] && thrown.Position.X > start.X;
        return Moved(fight, field.Loose, index, start) & CheckTools.Report(flies, $"The branch {(flies ? "flew on past" : "did not get past")} the piece.");
    }

    /// <summary>Pixels from the point to the nearest obstacle or the wall.</summary>
    private static double RoomAt(Vec2 point, ArenaLayout arena)
    {
        return Math.Min(arena.Radius - point.Length, arena.Obstacles.Min(obstacle => (obstacle.Center - point).Length - obstacle.Radius));
    }

    private async Task<bool> FlownInto(FightNode fight, LooseLayer layer, SubViewport screen, int index, string name)
    {
        var start = PlaceBeside(fight, index, Speed);
        await Shoot(screen, $"loose-{name}-before");
        await CheckTools.WaitPhysicsFrames(this, FlyFrames);
        var kept = fight.Current.Motion.Velocity.Length / Speed;
        await Shoot(screen, $"loose-{name}-after");
        var isAsHeavy = fight.State!.Loose[index].IsHeavy ? kept <= MostSpeedKept : kept >= LeastSpeedKept;
        return Moved(fight, layer, index, start) & CheckTools.Report(isAsHeavy, $"The ship keeps {kept:P0} of its speed.");
    }

    private async Task<bool> PushedAtItsEnd(FightNode fight, LooseLayer layer, SubViewport screen, int index)
    {
        var piece = fight.State!.Loose[index];
        var end = piece.CircleAt(piece.CircleCount - 1);
        var across = piece.Heading + (Mathf.Pi / 2);
        fight.Place(new ShipState(end.Center - (Vec2.FromAngle(across) * (end.Radius + Distance)), Vec2.Zero, across));
        await Shoot(screen, "loose-end-before");
        CheckTools.SetHeld(Key.W, true);
        await CheckTools.WaitPhysicsFrames(this, PushFrames);
        CheckTools.SetHeld(Key.W, false);
        await Shoot(screen, "loose-end-after");
        var turned = Mathf.RadToDeg(fight.State!.Loose[index].Heading - piece.Heading);
        var drawn = Mathf.RadToDeg(layer.Pieces[index].Rotation - piece.Heading);
        return CheckTools.Report(piece.Kind.Id == LongKind && Math.Abs(turned) >= LeastTurn && Math.Abs(drawn) >= LeastTurn, $"{piece.Kind.Id} {index}, pushed at its end: turned {turned:0} degrees, drawn {drawn:0}.");
    }

    private async Task<bool> Shot(FightNode fight, LooseLayer layer, SubViewport screen, int index)
    {
        var start = PlaceBeside(fight, index, 0);
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.AimAt(this, screen, () => fight.State!.Loose[index].Position, FireFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        await Shoot(screen, "loose-shot-after");
        return Moved(fight, layer, index, start);
    }

    /// <summary>Puts the ship beside the piece, its nose at it, with that speed toward it; gives where the piece lies.</summary>
    private static Vec2 PlaceBeside(FightNode fight, int index, double speed)
    {
        var piece = fight.State!.Loose[index];
        var spot = piece.Position - new Vec2(piece.Radius + Distance, 0);
        fight.Place(new ShipState(spot, new Vec2(speed, 0), 0));
        return piece.Position;
    }

    /// <summary>Reports whether the piece left its place and is drawn where the fight has it.</summary>
    private static bool Moved(FightNode fight, LooseLayer layer, int index, Vec2 start)
    {
        var piece = fight.State!.Loose[index];
        var way = (piece.Position - start).Length;
        var apart = (layer.Pieces[index].Position - piece.Position.ToGodot()).Length();

        // The screen is drawn once per frame; a physics step may have come after it.
        var oneStep = (piece.Velocity.Length / Engine.PhysicsTicksPerSecond * 2) + 1;
        var least = piece.IsHeavy ? LeastHeavyMove : LeastMove;
        return CheckTools.Report(way >= least && apart <= oneStep, $"Piece {index}, radius {piece.Radius:0}: moved {way:0} px, drawn {apart:0.0} px from where it is.");
    }

    private async Task Shoot(SubViewport screen, string name)
    {
        await CheckTools.WaitFrames(this, 1);
        CheckTools.SaveShot(screen, name);
    }
}
