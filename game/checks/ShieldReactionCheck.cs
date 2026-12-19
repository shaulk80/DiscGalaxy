using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the enemies' reaction to the raised shield (decision 0044), run headless by scripts/build.ps1: in the
/// gunship's and the raider's fight at Hard the balanced hull stays still with the right button held. Once an attack
/// is due the enemy must hold it back, its nose dark, while the shield is up; let go, the nose must glow at once; and
/// the shield raised again on the glow must take the whole attack. Exit code 0 on success. Not exported
/// (export_presets.cfg excludes checks/).
/// </summary>
public partial class ShieldReactionCheck : Node
{
    /// <summary>Upper limit for an enemy to come in until its attack is due: 20 s.</summary>
    private const int MaxApproachFrames = 1200;

    /// <summary>How long the held-back attack is watched: 0.5 s, less than the enemies' patience.</summary>
    private const int WatchFrames = 30;

    /// <summary>Frames from letting go of the button to the glow.</summary>
    private const int MaxGlowFrames = 3;

    /// <summary>How long a pilot takes to raise the shield on the glow: 0.25 s.</summary>
    private const int PilotFrames = 15;

    /// <summary>Upper limit for the attack to reach the ship: 5 s.</summary>
    private const int MaxAttackFrames = 300;

    public override async void _Ready()
    {
        var passed = await ItWaitsForTheShieldToDrop("brakk-gunship") & await ItWaitsForTheShieldToDrop("rustborn-raider");
        GD.Print(passed ? "Shield reaction check passed." : "Shield reaction check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> ItWaitsForTheShieldToDrop(string fightId)
    {
        var screen = CheckTools.AddGameViewport(this);
        var check = await HullCheckFight.Start(this, screen, CheckTools.BalancedHull, fightId: fightId, difficulty: Difficulty.Hard);
        CheckTools.SetMouseHeld(MouseButton.Right, true);
        var passed = check is not null && await HoldsBack(check.Fight, fightId) && await TakesTheBait(check.Fight, fightId);
        CheckTools.SetMouseHeld(MouseButton.Right, false);
        CheckTools.CloseViewport(screen);
        return passed;
    }

    private async Task<bool> HoldsBack(FightNode fight, string fightId)
    {
        if (!await CheckTools.WaitUntil(this, fight, MaxApproachFrames, () => Enemy(fight).Phase.HeldBackSeconds > 0))
        {
            return CheckTools.Report(false, $"{fightId}: no attack was held back while the shield was up.");
        }

        var glowed = await CheckTools.WaitUntil(this, fight, WatchFrames, () => Enemy(fight).WindUpFraction > 0);
        return CheckTools.Report(!glowed, $"{fightId}: with the shield up its nose {(glowed ? "glowed" : "stayed dark")} for {WatchFrames} frames after its attack was due.");
    }

    private async Task<bool> TakesTheBait(FightNode fight, string fightId)
    {
        var hull = fight.Current.Hull;
        ShipHit? hit = null;
        fight.ShipStruck += struck => hit ??= struck;
        CheckTools.SetMouseHeld(MouseButton.Right, false);
        var glowed = await CheckTools.WaitUntil(this, fight, MaxGlowFrames, () => Enemy(fight).WindUpFraction > 0);
        await CheckTools.WaitPhysicsFrames(this, PilotFrames);
        CheckTools.SetMouseHeld(MouseButton.Right, true);
        await CheckTools.WaitUntil(this, fight, MaxAttackFrames, () => hit is not null);
        var passed = glowed && hit is { IsShielded: true } && fight.Current.Hull == hull;
        return CheckTools.Report(passed, $"{fightId}: the shield dropped, its nose {(glowed ? "glowed at once" : "stayed dark")}; raised again on the glow, the shield took {hit?.Absorbed ?? 0:0}, hull {hull:0} -> {fight.Current.Hull:0}.");
    }

    private static Enemy Enemy(FightNode fight)
    {
        return fight.State!.Targets.OfType<Enemy>().First();
    }
}
