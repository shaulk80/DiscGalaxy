using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the enemies' turns on Easy (decision 0076), run headless by scripts/build.ps1: in the fight of the gunship and
/// the raider the heavy hull stays still. One of them must hold an attack that is due back, without a warning, while the other
/// attacks, and must warn soon after, at the latest when its wait is used up. Exit code 0 on success. Not exported
/// (export_presets.cfg excludes checks/).
/// </summary>
public partial class TurnTakingCheck : Node
{
    private const string MixedFight = "brakk-rustborn";

    /// <summary>Sturdy enough to last until the two get in each other's way.</summary>
    private const string SturdyHull = "heavy";

    /// <summary>Upper limit for one of them to wait for the other: 25 s.</summary>
    private const int MaxFrames = 1500;

    /// <summary>A few frames more than the longest wait.</summary>
    private const int SpareFrames = 5;

    public override async void _Ready()
    {
        var screen = CheckTools.AddGameViewport(this);
        var check = await HullCheckFight.Start(this, screen, SturdyHull, fightId: MixedFight);
        var passed = check is not null && await OneWaitsForTheOther(check.Fight);
        GD.Print(passed ? "Turn taking check passed." : "Turn taking check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> OneWaitsForTheOther(FightNode fight)
    {
        if (!await CheckTools.WaitUntil(this, fight, MaxFrames, () => Enemies(fight).Any(enemy => enemy.Turn.Waiting)))
        {
            return CheckTools.Report(false, $"{MixedFight}: no enemy waited for its turn.");
        }

        var enemies = Enemies(fight);
        var index = enemies.ToList().FindIndex(enemy => enemy.Turn.Waiting);
        var waiting = enemies[index];
        var others = enemies.Any(enemy => enemy.Kind.Id != waiting.Kind.Id && enemy.WindUpFraction > 0);
        var silent = CheckTools.Report(others && waiting.WindUpFraction == 0, $"{waiting.Kind.Name}: its attack is due and waits, its nose {(waiting.WindUpFraction == 0 ? "dark" : "glowing")}, while another {(others ? "attacks" : "does nothing")}.");

        var maxWait = (int)(waiting.Kind.TurnWait * Engine.PhysicsTicksPerSecond) + SpareFrames;
        var warned = await CheckTools.WaitUntil(this, fight, maxWait, () => Enemies(fight)[index].WindUpFraction > 0);
        return CheckTools.Report(warned, $"{waiting.Kind.Name}: {(warned ? "warned" : "did not warn")} within {maxWait} frames.") && silent;
    }

    private static Enemy[] Enemies(FightNode fight)
    {
        return [.. fight.State!.Targets.OfType<Enemy>()];
    }
}
