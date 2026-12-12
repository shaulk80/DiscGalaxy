namespace DiscGalaxy.Core;

/// <summary>
/// The exit portal's rules during a fight (<see cref="PortalRules"/>). It starts closed and counts down to its opening.
/// Once open, each step the ship's center stays in it adds to the charge; leaving it, or a hit when the data says so,
/// starts the charge again from nothing. A full charge takes the ship out of the fight. A fight decided otherwise in
/// the step (the hull gone, every target broken) stops the charge.
/// </summary>
public static class PortalGate
{
    /// <summary>The portal closed at its spot, its countdown full; null without portal data.</summary>
    public static Portal? Start(PortalRules? rules)
    {
        if (rules is null)
        {
            return null;
        }

        return new Portal(rules.Shape, rules.OpensAfter, rules.OpensAfter, 0, rules.Charge);
    }

    /// <param name="ship">The ship's center where it is after its move in the step.</param>
    /// <param name="hit">True when a strike or a hostile round hit the ship in the step.</param>
    /// <param name="hitResets">True when a hit starts the charge again (<see cref="PortalRules.HitResetsCharge"/>).</param>
    /// <param name="decided">True when the step decided the fight otherwise: the charge stops and the ship does not leave.</param>
    public static PortalStep Step(Portal portal, Vec2 ship, bool hit, bool hitResets, bool decided, double deltaSeconds)
    {
        var next = portal with { Wait = Math.Max(0, portal.Wait - deltaSeconds) };
        var holds = next.IsOpen && next.Holds(ship) && !(hit && hitResets) && !decided;
        next = next with { Charged = holds ? portal.Charged + deltaSeconds : 0 };
        return new PortalStep(next, Cues(portal, next));
    }

    /// <summary>The opening, the charge's start and stop (a stop also when it starts again after a hit), and the jump.</summary>
    private static IReadOnlyList<FightCue> Cues(Portal before, Portal after)
    {
        var center = after.Shape.Center;
        var cues = new List<FightCue>();
        if (!before.IsOpen && after.IsOpen)
        {
            cues.Add(new FightCue(CueKind.PortalOpen, center, null));
        }

        if (before.Charged > 0 && after.Charged <= 0)
        {
            cues.Add(new FightCue(CueKind.PortalChargeStop, center, null));
        }
        else if (before.Charged <= 0 && after.Charged > 0)
        {
            cues.Add(new FightCue(CueKind.PortalChargeStart, center, null));
        }

        if (after.Jumped)
        {
            cues.Add(new FightCue(CueKind.PortalJump, center, null));
        }

        return cues;
    }
}
