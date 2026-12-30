namespace DiscGalaxy.Core;

/// <summary>
/// The debris that moves when it is bumped (decision 0069): light pieces and heavy ones (<see cref="LooseRules"/>).
/// <see cref="Step"/> flies them and lets them bump each other, the player's ship and the targets like two bodies: each
/// takes its share of the speed by mass, so a small bit is swept aside and a heavy piece nearly stops the ship. Off the fixed debris
/// and the wall they bounce by the arena's <see cref="ArenaLayout.Bounce"/>; those win over a ship, which slides over a light piece
/// it presses against them and never hangs on it; a heavy one holds the ship off. No damage. They stop shots (<see cref="ArenaLayout.Cover"/>), and the
/// hits and blasts push them away (<see cref="Struck"/>). Enemies neither steer around the light ones nor count them as cover, and
/// creeping mines pass those; a thrown branch sweeps them aside (<see cref="Swept"/>). The heavy ones are obstacles to all of them (<see cref="ArenaLayout.Obstacles"/>).
/// </summary>
public static class LooseDebris
{
    /// <summary>A shot stops on a piece's rim; a hit this near to it, in pixels, was on the piece.</summary>
    private const double HitTolerance = 1;

    /// <param name="ship">The ship after its step and the bumps with the targets.</param>
    /// <param name="arena">The arena with the pieces as they lie now (<see cref="ArenaLayout.Adrift"/>).</param>
    public static LooseStep Step(ShipState ship, ShipParameters parameters, IReadOnlyList<ITarget> targets, ArenaLayout arena, double deltaSeconds)
    {
        if (arena.Loose is not { } rules || arena.Adrift.Count == 0)
        {
            return new LooseStep(ship, targets, arena.Adrift);
        }

        var pieces = arena.Adrift.Select(piece => piece.Flown(rules, deltaSeconds)).ToArray();
        BumpEachOther(pieces, rules, arena.Bounce);
        var bumpedShip = BumpShip(ship, parameters, pieces, rules, arena.Bounce);
        var bumpedTargets = targets.Select(target => BumpTarget(target, pieces, rules, arena)).ToList();
        for (var index = 0; index < pieces.Length; index++)
        {
            if (pieces[index].Position != arena.Adrift[index].Position || pieces[index].Heading != arena.Adrift[index].Heading)
            {
                pieces[index] = KeptClear(pieces[index], rules, arena);
            }
        }

        return new LooseStep(bumpedShip, bumpedTargets, pieces);
    }

    /// <summary>The pieces after the step's shots: a hit pushes the piece it stopped on, a blast every piece within its radius.</summary>
    /// <param name="pieces">The pieces as the shots met them.</param>
    public static IReadOnlyList<LoosePiece> Struck(IReadOnlyList<LoosePiece> pieces, LooseRules? rules, IEnumerable<ShotHit> hits, IEnumerable<Blast> blasts)
    {
        if (rules is null || pieces.Count == 0)
        {
            return pieces;
        }

        var struck = pieces.ToArray();
        foreach (var hit in hits.Where(hit => hit.Target == HitTarget.Asteroid))
        {
            if (HitPiece(pieces, hit.Position) is { } index)
            {
                struck[index] = struck[index].PushedFrom(hit.Position, rules.HitPush * hit.Damage, rules);
            }
        }

        foreach (var blast in blasts)
        {
            for (var index = 0; index < struck.Length; index++)
            {
                var gap = Math.Max(0, Gap(struck[index].Shape, blast.Center));
                if (gap < blast.Radius)
                {
                    struck[index] = struck[index].PushedFrom(blast.Center, rules.BlastPush * (1 - (gap / blast.Radius)), rules);
                }
            }
        }

        return struck;
    }

    /// <summary>
    /// The light pieces out of the way of the thrown branches, which fly on as before: each is moved to the branch's rim and
    /// flies off from its middle, so one that is met squarely runs ahead until it slips off to a side.
    /// </summary>
    public static IReadOnlyList<LoosePiece> Swept(IReadOnlyList<LoosePiece> pieces, IReadOnlyList<BranchSweep> branches, ArenaLayout arena)
    {
        if (arena.Loose is not { } rules || branches.Count == 0)
        {
            return pieces;
        }

        var swept = pieces.ToArray();
        foreach (var branch in branches)
        {
            for (var index = 0; index < swept.Length; index++)
            {
                if (swept[index].IsHeavy || CircleContact(swept[index].Shape, branch.Shape) is not { } contact)
                {
                    continue;
                }

                var missing = (branch.Velocity * rules.BranchPush).Dot(contact.Normal) - swept[index].Velocity.Dot(contact.Normal);
                swept[index] = KeptClear(swept[index].Knocked(contact.Push, contact.Normal * Math.Max(0, missing), rules), rules, arena);
            }
        }

        return swept;
    }

    /// <summary>The piece whose rim the point lies on, or null when the shot stopped on fixed debris.</summary>
    private static int? HitPiece(IReadOnlyList<LoosePiece> pieces, Vec2 point)
    {
        var nearest = Enumerable.Range(0, pieces.Count).MinBy(index => Gap(pieces[index], point));
        return Gap(pieces[nearest], point) <= HitTolerance ? nearest : null;
    }

    /// <summary>Pixels from the rim of the piece's nearest circle to the point; negative inside.</summary>
    private static double Gap(LoosePiece piece, Vec2 point)
    {
        return Enumerable.Range(0, piece.CircleCount).Min(index => Gap(piece.CircleAt(index), point));
    }

    /// <summary>Pixels from the circle's rim to the point; negative inside.</summary>
    private static double Gap(Circle circle, Vec2 point)
    {
        return (point - circle.Center).Length - circle.Radius;
    }

    /// <summary>Only moving pieces run into others: those at rest lie clear of each other.</summary>
    private static void BumpEachOther(LoosePiece[] pieces, LooseRules rules, double bounce)
    {
        for (var moving = 0; moving < pieces.Length; moving++)
        {
            for (var other = 0; other < pieces.Length && pieces[moving].IsMoving; other++)
            {
                if (other != moving && CircleContact(pieces[moving].Shape, pieces[other].Shape) is not null)
                {
                    BumpPair(ref pieces[moving], ref pieces[other], rules, bounce);
                }
            }
        }
    }

    /// <summary>Two pieces near each other, circle by circle.</summary>
    private static void BumpPair(ref LoosePiece moving, ref LoosePiece other, LooseRules rules, double bounce)
    {
        for (var circle = 0; circle < moving.CircleCount; circle++)
        {
            for (var met = 0; met < other.CircleCount; met++)
            {
                var pushed = moving.CircleAt(circle);
                if (CircleContact(pushed, other.CircleAt(met)) is not { } contact)
                {
                    continue;
                }

                var bump = Bumped(other, met, contact, moving.SpeedAt(pushed, contact.Normal), moving.MassAt(pushed, contact.Normal, rules), rules, bounce);
                other = bump.Piece;
                moving = moving.Shoved(pushed, bump.Way, bump.Impulse, rules).Knocked(bump.Shift, Vec2.Zero, rules);
            }
        }
    }

    private static ShipState BumpShip(ShipState ship, ShipParameters parameters, LoosePiece[] pieces, LooseRules rules, double bounce)
    {
        var state = ship;
        var hull = parameters.HullShape;
        var reach = hull.Reach;
        for (var index = 0; index < pieces.Length; index++)
        {
            for (var circle = 0; circle < pieces[index].CircleCount && Gap(pieces[index].Shape, state.Position) <= reach; circle++)
            {
                if (ArenaCollisions.CircleContact(state, hull, pieces[index].CircleAt(circle)) is not { } contact)
                {
                    continue;
                }

                var bump = Bumped(pieces[index], circle, contact, state.Velocity.Dot(contact.Normal), parameters.Mass, rules, bounce);
                pieces[index] = bump.Piece;
                state = state with { Position = state.Position + bump.Shift, Velocity = state.Velocity + bump.VelocityChange(parameters.Mass) };
            }
        }

        return state;
    }

    private static ITarget BumpTarget(ITarget target, LoosePiece[] pieces, LooseRules rules, ArenaLayout arena)
    {
        if (target.IsBroken)
        {
            return target;
        }

        var bumped = target;
        var mass = target.Mass ?? arena.DroneKnock.Mass;
        var reach = target.Shape.Radius;
        for (var index = 0; index < pieces.Length; index++)
        {
            for (var circle = 0; circle < pieces[index].CircleCount && Gap(pieces[index].Shape, bumped.Position) <= reach; circle++)
            {
                if (bumped.Contact(pieces[index].CircleAt(circle)) is not { } contact)
                {
                    continue;
                }

                var bump = Bumped(pieces[index], circle, contact, bumped.Velocity.Dot(contact.Normal), mass, rules, arena.Bounce);
                pieces[index] = bump.Piece;
                bumped = bumped.Knocked(bump.Shift, bump.VelocityChange(mass));
            }
        }

        return bumped;
    }

    /// <summary>
    /// The closing speed of a body and a piece bounced back, each taking its share by mass. A light piece alone is moved out
    /// of the overlap, so one that cannot give way, pressed against a rock, does not hold the body off. A heavy one and the
    /// body share the overlap by mass too, or a fast ship would shove it a hull's step at once. A long one turns by the bump.
    /// </summary>
    /// <param name="circle">Which circle of the piece the body overlaps.</param>
    /// <param name="contact">Where the body overlaps the piece: the push that moves the body out.</param>
    /// <param name="speed">The body's speed along the contact's normal, so negative toward the piece.</param>
    /// <param name="mass">The body's mass as a share of the balanced hull's.</param>
    private static LooseBump Bumped(LoosePiece piece, int circle, HullContact contact, double speed, double mass, LooseRules rules, double bounce)
    {
        var met = piece.CircleAt(circle);
        var closing = speed - piece.SpeedAt(met, contact.Normal);
        var share = DroneKnockParameters.ShipShareOf(piece.MassAt(met, contact.Normal, rules) / mass);
        var impulse = closing < 0 ? -(1 + bounce) * closing * share * mass : 0;
        var shift = piece.IsHeavy ? contact.Push * share : Vec2.Zero;
        var shoved = piece.Shoved(met, contact.Normal * -1, impulse, rules).Knocked(shift - contact.Push, Vec2.Zero, rules);
        return new LooseBump(shoved, shift, contact.Normal, impulse);
    }

    /// <summary>Where one circle overlaps another: the push that moves the first out, or null.</summary>
    internal static HullContact? CircleContact(Circle first, Circle second)
    {
        var offset = first.Center - second.Center;
        var distance = offset.Length;
        var depth = first.Radius + second.Radius - distance;
        if (depth <= 0)
        {
            return null;
        }

        var away = distance > 0 ? offset * (1 / distance) : new Vec2(1, 0);
        return new HullContact(away * depth, away);
    }

    /// <summary>Put back outside the fixed obstacles and then inside the wall, bouncing off them.</summary>
    private static LoosePiece KeptClear(LoosePiece piece, LooseRules rules, ArenaLayout arena)
    {
        var clear = piece;
        foreach (var obstacle in arena.Fixed)
        {
            if (CircleContact(clear.Shape, obstacle) is null)
            {
                continue;
            }

            for (var circle = 0; circle < clear.CircleCount; circle++)
            {
                var touching = clear.CircleAt(circle);
                if (CircleContact(touching, obstacle) is { } contact)
                {
                    clear = Bounced(clear, touching, contact, rules, arena.Bounce);
                }
            }
        }

        return KeptInside(clear, rules, arena);
    }

    private static LoosePiece KeptInside(LoosePiece piece, LooseRules rules, ArenaLayout arena)
    {
        var inside = piece;
        for (var index = 0; index < inside.CircleCount; index++)
        {
            var circle = inside.CircleAt(index);
            var distance = circle.Center.Length;
            var outside = distance + circle.Radius - arena.Radius;
            if (outside > 0)
            {
                var inward = circle.Center * (-1 / distance);
                inside = Bounced(inside, circle, new HullContact(inward * outside, inward), rules, arena.Bounce);
            }
        }

        return inside;
    }

    /// <summary>One circle of the piece moved out of something fixed and bounced off it.</summary>
    private static LoosePiece Bounced(LoosePiece piece, Circle circle, HullContact contact, LooseRules rules, double bounce)
    {
        var into = piece.SpeedAt(circle, contact.Normal);
        var impulse = into < 0 ? -(1 + bounce) * into * piece.MassAt(circle, contact.Normal, rules) : 0;
        return piece.Shoved(circle, contact.Normal, impulse, rules).Knocked(contact.Push, Vec2.Zero, rules);
    }
}
