namespace DiscGalaxy.Core;

/// <summary>
/// Two enemies whose hull outlines overlap bump like two bodies, as the ship and a target do
/// (<see cref="TargetCollisions"/>): both are pushed apart by their mass shares (<see cref="ITarget.Mass"/>; left
/// out, the practice drones' <see cref="DroneKnockParameters.Mass"/>), and their closing speed bounces back by the
/// arena's <see cref="ArenaLayout.Bounce"/>. No damage. Their steering keeps them apart (<see cref="EnemyPilot.Obstacles"/>),
/// so a bump is the rare fast crossing. Each pair is checked once per step, in the order of the targets; one pressed
/// into an asteroid or the wall bounces off it in its own next step. Drones and broken enemies take no part.
/// </summary>
public static class EnemyCollisions
{
    public static IReadOnlyList<ITarget> Bump(IReadOnlyList<ITarget> targets, ArenaLayout arena)
    {
        var bumped = targets.ToArray();
        for (var first = 0; first < bumped.Length; first++)
        {
            for (var second = first + 1; second < bumped.Length; second++)
            {
                if (bumped[first] is Enemy one && bumped[second] is Enemy other && !one.IsBroken && !other.IsBroken)
                {
                    Separate(bumped, first, second, one, other, arena);
                }
            }
        }

        return bumped;
    }

    /// <summary>Pushes the two apart by their mass shares, when their hulls overlap.</summary>
    private static void Separate(ITarget[] bumped, int first, int second, Enemy one, Enemy other, ArenaLayout arena)
    {
        if (HullOverlap.Between(one.Outline, other.Outline) is not { } contact)
        {
            return;
        }

        var oneMass = one.Mass ?? arena.DroneKnock.Mass;
        var otherMass = other.Mass ?? arena.DroneKnock.Mass;
        var oneShare = otherMass / (oneMass + otherMass);
        var into = (one.Velocity - other.Velocity).Dot(contact.Normal);
        var change = into < 0 ? contact.Normal * (-(1 + arena.Bounce) * into) : Vec2.Zero;
        bumped[first] = one.Knocked(contact.Push * oneShare, change * oneShare);
        bumped[second] = other.Knocked(contact.Push * -(1 - oneShare), change * -(1 - oneShare));
    }
}
