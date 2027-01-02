using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the enemies' answer to mines (decision 0078), run headless by scripts/build.ps1: the balanced hull
/// lays one mine in an enemy's way and goes back to its start. At Hard the mortar must fly past the mine without setting it
/// off; at Normal it must fly into it. The gunship must fly into it at Hard too, and lose no hull point, since its front
/// shield stops the blast. Exit code 0 on success. Not exported (export_presets.cfg excludes
/// checks/).
/// </summary>
public partial class MineAvoidanceCheck : Node
{
    private const string MortarFight = "brakk-mortar";

    private const string GunshipFight = "brakk-gunship";

    private const string MineLayer = "mine-layer";

    /// <summary>Pixels from the enemy to the mine: far enough for the mine to arm before it comes.</summary>
    private const double MineDistance = 400;

    /// <summary>Frames the button is held to lay one mine: shorter than the layer's reload.</summary>
    private const int PressFrames = 5;

    /// <summary>Upper limit for the enemy to come past the mine: 8 s, less than the mine's life.</summary>
    private const int MaxFrames = 480;

    /// <summary>The enemy is past the mine once it is this much nearer to the ship; the mortar stops about 100 px past it.</summary>
    private const double PastMargin = 50;

    private static readonly ShipState AtStart = new(Vec2.Zero, Vec2.Zero, 0);

    public override async void _Ready()
    {
        var passed = await MeetsTheMine(MortarFight, Difficulty.Hard, setsOff: false)
            & await MeetsTheMine(MortarFight, Difficulty.Normal, setsOff: true)
            & await MeetsTheMine(GunshipFight, Difficulty.Hard, setsOff: true, isShielded: true);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Mine avoidance check passed." : "Mine avoidance check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> MeetsTheMine(string fightId, Difficulty difficulty, bool setsOff, bool isShielded = false)
    {
        var screen = CheckTools.AddGameViewport(this);
        var check = await HullCheckFight.Start(this, screen, CheckTools.BalancedHull, ["autocannon", MineLayer], fightId, difficulty);
        if (check is null)
        {
            return false;
        }

        var fight = check.Fight;
        CheckTools.PressAndRelease(screen, Key.Key2);
        await LayInItsWay(fight);
        if (fight.State!.Mines.Count != 1)
        {
            return CheckTools.Report(false, $"{fightId}, {difficulty}: {fight.State.Mines.Count} mines lie in the enemy's way, expected 1.");
        }

        var mine = fight.State.Mines[0].Position;
        var hits = 0;
        void Count(FightStep step)
        {
            hits += step.Hits.Count(hit => hit.Weapon == WeaponKind.Mine);
        }

        fight.Stepped += Count;
        var met = await CheckTools.WaitUntil(this, fight, MaxFrames, () => hits > 0 || Foe(fight).Position.Length < mine.Length - PastMargin);
        fight.Stepped -= Count;
        var passed = met && hits > 0 == setsOff && (setsOff || fight.State.Mines.Count == 1);
        var unhurt = Foe(fight).Hull == Foe(fight).FullHull;
        var hurtAsExpected = unhurt == (isShielded || !setsOff);
        CheckTools.CloseViewport(screen);
        return CheckTools.Report(passed && hurtAsExpected, $"{fightId}, {difficulty}: the enemy {(hits > 0 ? "set the mine off" : met ? "flew past the mine" : "did not come to the mine")} (expected: {(setsOff ? "sets it off" : "flies past")}); it {(unhurt ? "lost no hull" : "was hurt")}.");
    }

    /// <summary>Lays one mine on the enemy's way to the ship's start, and puts the ship back there.</summary>
    private async Task LayInItsWay(FightNode fight)
    {
        var foe = Foe(fight).Position;
        fight.Place(new ShipState(foe * (1 - (MineDistance / foe.Length)), Vec2.Zero, 0));
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.WaitPhysicsFrames(this, PressFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        await CheckTools.WaitPhysicsFrames(this, 1);
        fight.Place(AtStart);
    }

    private static Enemy Foe(FightNode fight)
    {
        return (Enemy)fight.State!.Targets[0];
    }
}
