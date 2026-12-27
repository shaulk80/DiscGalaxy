namespace DiscGalaxy.Core;

/// <summary>
/// The bar below a ship during the fight that shows the hull it has left (decision 0064). Only a damaged ship has one,
/// and none while a cloak hides it, since a bar would give it away.
/// </summary>
/// <param name="Center">The ship's center; the bar lies below it.</param>
/// <param name="Radius">How far its hull reaches from the center.</param>
/// <param name="Fraction">Hull left, above 0 and below 1.</param>
public readonly record struct HullBar(Vec2 Center, double Radius, double Fraction, HullBarKind Kind)
{
    /// <summary>Below this share of its hull the player's ship is in danger, and its bars warn.</summary>
    public const double LowHull = 0.3;

    /// <summary>True when it warns the player that their own hull is low.</summary>
    public bool IsLow => Kind == HullBarKind.Player && Fraction < LowHull;

    /// <summary>The bars of a fight: the targets' in their order, then the player's ship's.</summary>
    /// <param name="ship">The data of the player's hull, for its reach and full hull points.</param>
    /// <param name="choice">Which of them the player wants to see.</param>
    public static IReadOnlyList<HullBar> Of(Fight fight, ShipParameters ship, HullBarChoice choice = HullBarChoice.All)
    {
        return [.. OfAll(fight, ship).Where(bar => IsWanted(bar.Kind, choice))];
    }

    private static bool IsWanted(HullBarKind kind, HullBarChoice choice)
    {
        return choice switch
        {
            HullBarChoice.All => true,
            HullBarChoice.Enemies => kind != HullBarKind.Player,
            HullBarChoice.Player => kind == HullBarKind.Player,
            _ => false,
        };
    }

    private static List<HullBar> OfAll(Fight fight, ShipParameters ship)
    {
        var mended = Mending.Links(fight.Targets).Select(link => link.Patient).ToHashSet();
        var bars = new List<HullBar>();
        for (var index = 0; index < fight.Targets.Count; index++)
        {
            var target = fight.Targets[index];
            if (target.IsBroken || target.IsCloaked || target.Condition >= 1)
            {
                continue;
            }

            var repaired = mended.Contains(index) || target is Enemy { Repairing: true };
            bars.Add(new HullBar(target.Position, target.Shape.Radius, target.Condition, repaired ? HullBarKind.Repaired : HullBarKind.Target));
        }

        var left = fight.Ship.Hull / ship.HullPoints;
        if (left is > 0 and < 1 && fight.Outcome != FightOutcome.Fled)
        {
            bars.Add(new HullBar(fight.Ship.Motion.Position, ship.HullShape.Reach, left, HullBarKind.Player));
        }

        return bars;
    }
}
