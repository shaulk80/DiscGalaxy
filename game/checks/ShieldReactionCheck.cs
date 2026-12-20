using System;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the enemies' reaction to the raised shield (decision 0044), run headless by scripts/build.ps1: in the
/// gunship's and the raider's fight at Hard the balanced hull stays still and raises its shield just before an attack
/// is due. The enemy must hold the attack back, its nose dark, while the shield is up; let go, the nose must glow at
/// once, and the shield, still cooling down (decision 0045), must not come up again on the glow. Exit code 0 on
/// success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class ShieldReactionCheck : Node
{
    /// <summary>Upper limit for an enemy to come in until its attack is nearly due: 20 s.</summary>
    private const int MaxApproachFrames = 1200;

    /// <summary>Upper limit for the attack to be held back once the shield is up: its time in the data, 1.5 s.</summary>
    private const int MaxUpFrames = 90;

    /// <summary>The gunship is about to attack when the ship is this near: in this fight it first has a clear aim about 600 px away.</summary>
    private const double GunshipNear = 700;

    /// <summary>The raider is about to signal this long into its hold of 1.5 s.</summary>
    private const double RaiderHeld = 1.1;

    /// <summary>How long the held-back attack is watched: 0.5 s, less than the enemies' patience.</summary>
    private const int WatchFrames = 30;

    /// <summary>Frames from letting go of the button to the glow.</summary>
    private const int MaxGlowFrames = 3;

    /// <summary>How long the button is held again on the glow: 0.5 s, less than the glow.</summary>
    private const int PressFrames = 30;

    public override async void _Ready()
    {
        var passed = await ItWaitsForTheShieldToDrop("brakk-gunship", (enemy, ship) => (enemy.Motion.Position - ship.Motion.Position).Length < GunshipNear)
            & await ItWaitsForTheShieldToDrop("rustborn-raider", (enemy, _) => enemy.CurrentPhase.Hold is not null && enemy.Phase.Seconds > RaiderHeld);
        GD.Print(passed ? "Shield reaction check passed." : "Shield reaction check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    /// <param name="attackIsNear">True just before the enemy's first attack is due.</param>
    private async Task<bool> ItWaitsForTheShieldToDrop(string fightId, Func<Enemy, Ship, bool> attackIsNear)
    {
        var screen = CheckTools.AddGameViewport(this);
        var check = await HullCheckFight.Start(this, screen, CheckTools.BalancedHull, fightId: fightId, difficulty: Difficulty.Hard);
        var passed = check is not null && await HoldsBack(check.Fight, fightId, attackIsNear) && await AttacksWhenItDrops(check.Fight, fightId);
        CheckTools.SetMouseHeld(MouseButton.Right, false);
        CheckTools.CloseViewport(screen);
        return passed;
    }

    private async Task<bool> HoldsBack(FightNode fight, string fightId, Func<Enemy, Ship, bool> attackIsNear)
    {
        var near = await CheckTools.WaitUntil(this, fight, MaxApproachFrames, () => attackIsNear(Enemy(fight), fight.Current));
        CheckTools.SetMouseHeld(MouseButton.Right, true);
        if (!near || !await CheckTools.WaitUntil(this, fight, MaxUpFrames, () => Enemy(fight).Phase.HeldBackSeconds > 0))
        {
            return CheckTools.Report(false, $"{fightId}: no attack was held back while the shield was up.");
        }

        var glowed = await CheckTools.WaitUntil(this, fight, WatchFrames, () => Enemy(fight).WindUpFraction > 0);
        var up = fight.Current.Shield.On;
        return CheckTools.Report(up && !glowed, $"{fightId}: with the shield {(up ? "up" : "gone too soon")} its nose {(glowed ? "glowed" : "stayed dark")} for {WatchFrames} frames after its attack was due.");
    }

    private async Task<bool> AttacksWhenItDrops(FightNode fight, string fightId)
    {
        CheckTools.SetMouseHeld(MouseButton.Right, false);
        var glowed = await CheckTools.WaitUntil(this, fight, MaxGlowFrames, () => Enemy(fight).WindUpFraction > 0);
        CheckTools.SetMouseHeld(MouseButton.Right, true);
        var raised = await CheckTools.WaitUntil(this, fight, PressFrames, () => fight.Current.Shield.On);
        return CheckTools.Report(glowed && !raised, $"{fightId}: the shield dropped, its nose {(glowed ? "glowed at once" : "stayed dark")}; pressed again on the glow, the shield {(raised ? "went up" : "is still cooling down")}.");
    }

    private static Enemy Enemy(FightNode fight)
    {
        return fight.State!.Targets.OfType<Enemy>().First();
    }
}
