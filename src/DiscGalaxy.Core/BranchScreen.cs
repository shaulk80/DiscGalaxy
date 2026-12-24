namespace DiscGalaxy.Core;

/// <summary>
/// A target's spinning branch as the ship's weapons meet it in one step (decision 0058), thrown or held: while it is not
/// out it spins at its thrower's nose and guards its front. Rounds are sent back at the ship (<see cref="Mirrored"/>),
/// missiles, shells and mines are gone without a blast, beams stop. Blasts beside it pass, and so does a ramming ship.
/// A shot that starts within it and flies away from its middle leaves it.
/// </summary>
/// <param name="Shape">The circle it sweeps.</param>
/// <param name="Source">The source of the damage a round it sent back does to the ship.</param>
/// <param name="Shooter">The index in <see cref="Fight.Targets"/> of its thrower; null when unknown.</param>
public readonly record struct BranchScreen(Circle Shape, MirrorParameters Mirror, DamageSource Source, int? Shooter)
{
    /// <summary>The branches of the targets that are not broken, held and thrown, of the kinds whose branch meets shots.</summary>
    /// <param name="thrown">Those out (<see cref="Fight.HostileBranches"/>).</param>
    public static IReadOnlyList<BranchScreen> Of(IReadOnlyList<ITarget> targets, IReadOnlyList<HostileBranch> thrown)
    {
        var screens = new List<BranchScreen>();
        for (var index = 0; index < targets.Count; index++)
        {
            if (Held(targets[index], index, thrown) is { } held)
            {
                screens.Add(held);
            }
        }

        foreach (var branch in thrown)
        {
            if (branch.Thrower.Mirror is { } mirror && HostileFire.ShooterOf(branch.Shooter, targets) is { IsBroken: false })
            {
                screens.Add(new BranchScreen(branch.Shape, mirror, branch.Attacker with { Attack = ShipAttack.OwnRounds }, branch.Shooter));
            }
        }

        return screens;
    }

    /// <summary>The branch the target holds in front of it; null while it is out, and for a target without one that guards.</summary>
    /// <param name="index">The target's index in <see cref="Fight.Targets"/>.</param>
    public static BranchScreen? Held(ITarget target, int index, IReadOnlyList<HostileBranch> thrown)
    {
        if (target is not Enemy { IsBroken: false, Kind.Thrower: { Mirror: { } mirror } thrower } enemy || HostileBranchFlight.IsOut(thrown, index))
        {
            return null;
        }

        return new BranchScreen(new Circle(enemy.NosePoint, thrower.Radius), mirror, enemy.Source(ShipAttack.OwnRounds), index);
    }

    /// <summary>Where a shot's path first meets it, 0 to 1; null when it misses, or starts within it and leaves.</summary>
    public double? MeetsAt(Segment path)
    {
        var nears = (Shape.Center - path.From).Dot(path.To - path.From) > 0;
        return nears ? path.EntersAt(Shape) : null;
    }

    public bool Contains(Vec2 point)
    {
        return (point - Shape.Center).Length <= Shape.Radius;
    }

    /// <summary>True when it lies between the two points.</summary>
    public bool Parts(Vec2 from, Vec2 to)
    {
        return new Segment(from, to).EntersAt(Shape) is not null;
    }

    /// <summary>The ship's round sent back from the point where it met the branch, as fast and as strong as it came: a hostile one now.</summary>
    public Round Mirrored(Round round, Vec2 point)
    {
        var speed = round.Velocity.Length;
        var direction = round.Velocity * (1 / speed);
        var offset = direction.Cross(point - Shape.Center) / Shape.Radius;
        return new Round(point, Mirror.Reflected(direction, offset) * speed, Mirror.RoundSeconds, round.Damage, Source, Shooter) { IsMirrored = true };
    }
}
