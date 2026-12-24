namespace DiscGalaxy.Core;

/// <summary>
/// The spinning branch a target threw (decision 0058), until it is back (<see cref="HostileBranchFlight"/>): it flies
/// straight out, turns back at the end of its reach or where it meets an asteroid or the wall, and flies to where its
/// thrower is then. It may hit the ship once on its way out and once on its way back. The ship's shots meet it as a <see cref="BranchScreen"/>.
/// </summary>
/// <param name="Position">Its middle.</param>
/// <param name="Direction">Unit vector it was thrown along.</param>
/// <param name="LegSeconds">Seconds since it started the leg it is on.</param>
/// <param name="Struck">It has hit the ship since it was thrown, or since it turned back.</param>
/// <param name="Touching">
/// It reached the ship in the last step. It hits only as it comes to the ship, so one that turns back while it touches
/// the ship does not hit twice at one spot.
/// </param>
/// <param name="Attacker">Whose branch it is, for the result screen.</param>
/// <param name="Shooter">The index in <see cref="Fight.Targets"/> of the target it flies back to; null when unknown.</param>
public readonly record struct HostileBranch(
    Vec2 Position,
    Vec2 Direction,
    BranchLeg Leg,
    double LegSeconds,
    bool Struck,
    bool Touching,
    ThrowerParameters Thrower,
    DamageSource Attacker,
    int? Shooter = null)
{
    /// <summary>One that leaves the point now.</summary>
    public static HostileBranch Thrown(Vec2 from, Vec2 direction, ThrowerParameters thrower, DamageSource attacker)
    {
        return new HostileBranch(from, direction, BranchLeg.Out, 0, false, false, thrower, attacker);
    }

    public Circle Shape => new(Position, Thrower.Radius);

    /// <summary>It starts back from where it is.</summary>
    public HostileBranch TurnedBack()
    {
        return this with { Leg = BranchLeg.Back, LegSeconds = 0, Struck = false };
    }

    /// <summary>One step of its flight.</summary>
    /// <param name="home">Its thrower, as it is now: it is caught within the circle around it.</param>
    public BranchMove Flown(Circle home, ArenaLayout arena, double deltaSeconds)
    {
        var aged = this with { LegSeconds = LegSeconds + deltaSeconds };
        return Leg switch
        {
            BranchLeg.Out => aged.FlownOut(LegSeconds, arena),
            BranchLeg.Hang => new BranchMove(aged.LegSeconds < Thrower.HangSeconds ? aged : aged.TurnedBack()),
            _ => aged.FlownBack(home, arena, deltaSeconds),
        };
    }

    /// <param name="before">Its seconds on the leg before this step.</param>
    private BranchMove FlownOut(double before, ArenaLayout arena)
    {
        var step = Thrower.FlownOut(LegSeconds) - Thrower.FlownOut(before);
        var path = new Segment(Position, Position + (Direction * step));
        if (Bounce(path, arena) is { } bounce)
        {
            return bounce;
        }

        var flown = this with { Position = path.To };
        return new BranchMove(LegSeconds < Thrower.OutSeconds ? flown : flown with { Leg = BranchLeg.Hang, LegSeconds = 0 });
    }

    /// <summary>Back toward its thrower, round the asteroids on its way; they do not stop it, or it might never be back.</summary>
    private BranchMove FlownBack(Circle home, ArenaLayout arena, double deltaSeconds)
    {
        var toHome = home.Center - Position;
        var distance = toHome.Length;
        var step = Thrower.SpeedBack(LegSeconds) * deltaSeconds;
        if (distance <= home.Radius + step)
        {
            return new BranchMove(this, IsBack: true);
        }

        return new BranchMove(this with { Position = arena.Outside(Position + (toHome * (step / distance)), Thrower.Radius) });
    }

    /// <summary>
    /// The branch turned back where its rim first meets an asteroid or the wall on the path; null when the path is free.
    /// One thrown right beside an asteroid or the wall may leave it: only what it flies deeper into turns it back.
    /// </summary>
    private BranchMove? Bounce(Segment path, ArenaLayout arena)
    {
        double? first = null;
        var hit = default(ShotHit);
        foreach (var rock in arena.Asteroids.Select(asteroid => asteroid.Shape))
        {
            if (MeetsAt(path, rock, Thrower.Radius) is { } entering && (first is null || entering < first))
            {
                first = entering;
                hit = Contact(rock.NearestPoint(path.PointAt(entering)), HitTarget.Asteroid);
            }
        }

        var room = new Circle(Vec2.Zero, Math.Max(0, arena.Radius - Thrower.Radius));
        if (path.To.Length > path.From.Length && path.LeavesAt(room) is { } leaving && (first is null || leaving < first))
        {
            first = leaving;
            var at = path.PointAt(leaving);
            hit = Contact(at * (arena.Radius / at.Length), HitTarget.Wall);
        }

        return first is { } fraction ? new BranchMove((this with { Position = path.PointAt(fraction) }).TurnedBack(), Bounce: hit) : null;
    }

    /// <summary>True when a branch that flies along the path would meet an asteroid and turn back there.</summary>
    /// <param name="radius">Pixels from the middle of the branch to its rim.</param>
    internal static bool MeetsAsteroid(Segment path, double radius, ArenaLayout arena)
    {
        return arena.Asteroids.Any(asteroid => MeetsAt(path, asteroid.Shape, radius) is not null);
    }

    /// <summary>The fraction of the path where the rim first meets the asteroid; null when it passes, or only leaves one it was thrown beside.</summary>
    private static double? MeetsAt(Segment path, Circle rock, double radius)
    {
        var nears = (path.NearestPoint(rock.Center) - rock.Center).Length < (path.From - rock.Center).Length;
        return nears ? path.EntersAt(rock with { Radius = rock.Radius + radius }) : null;
    }

    private ShotHit Contact(Vec2 point, HitTarget surface)
    {
        return new ShotHit(point, surface, null, false, WeaponKind.Cannon, Thrower.Damage);
    }
}
