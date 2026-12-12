namespace DiscGalaxy.Core;

/// <summary>
/// The targets' side of a fight step: each target's gun steps toward the ship (<see cref="ITarget.Aimed"/>; the
/// practice turrets and the enemies have guns), then the hostile rounds fly. A round's path is checked as a swept segment against the asteroids, the wall and the
/// ship: its hull outline, or the shield's ring while the shield is up (<see cref="ShieldParameters.Radius"/>), so
/// a shielded hit stops at the ring. Against the ship it is swept relative to the ship's own move in the step, so a
/// fast ship cannot slip through a round between two frames. The first thing on the path stops it. Hostile rounds
/// pass through targets. A round that meets the ship strikes it (<see cref="Ship.Struck"/>).
/// </summary>
public static class HostileFire
{
    /// <param name="ship">The ship after its step, its weapons and the bumps.</param>
    /// <param name="shipMove">How far the ship moved in the step.</param>
    public static HostileFireResolved Step(Ship ship, Vec2 shipMove, IReadOnlyList<ITarget> targets, IReadOnlyList<Round> rounds, ShipParameters parameters, ArenaLayout arena, double deltaSeconds)
    {
        var armed = new List<ITarget>();
        var flying = new List<Round>(rounds);
        var fired = new List<FiredShot>();
        var bursts = new List<FightCue>();
        for (var index = 0; index < targets.Count; index++)
        {
            var shot = targets[index].Aimed(ship.Motion, deltaSeconds);
            armed.Add(shot.Target);
            if (shot.Round is not { } fresh)
            {
                continue;
            }

            var round = fresh with { Source = shot.Target.Source(ShipAttack.Gun) };
            flying.Add(round);
            fired.Add(new FiredShot(round.Position, shot.Direction, WeaponKind.Cannon, index, round.Damage));
            if (shot.OpensBurst)
            {
                bursts.Add(new FightCue(CueKind.Burst, round.Position, index));
            }
        }

        return Fly(ship, shipMove, armed, flying, parameters, arena, deltaSeconds) with { Fired = fired, Bursts = bursts };
    }

    private static HostileFireResolved Fly(Ship ship, Vec2 shipMove, IReadOnlyList<ITarget> targets, IReadOnlyList<Round> rounds, ShipParameters parameters, ArenaLayout arena, double deltaSeconds)
    {
        var struck = ship;
        var hull = parameters.HullShape.Placed(ship.Motion.Position, ship.Motion.Heading);
        var left = new List<Round>();
        var shipHits = new List<ShipHit>();
        var hits = new List<ShotHit>();
        foreach (var round in rounds)
        {
            var path = new Segment(round.Position, round.Position + (round.Velocity * Math.Min(deltaSeconds, round.SecondsLeft)));
            var cover = ShotImpacts.First(path, [], arena);
            // Seen from the ship where it ends the step: the round started where it was, plus the ship's move.
            var relative = path with { From = path.From + shipMove };
            if (MeetsShip(struck, relative, hull, parameters.Shield) is { } fraction && (cover is null || fraction <= cover.Value.Fraction))
            {
                var hit = struck.Struck(round.Damage, relative.PointAt(fraction), parameters.Shield, round.Source);
                struck = hit.Ship;
                shipHits.Add(hit.Hit);
            }
            else if (cover is { } impact)
            {
                hits.Add(new ShotHit(path.PointAt(impact.Fraction), impact.Target, null, false, WeaponKind.Cannon, round.Damage));
            }
            else if (round.SecondsLeft > deltaSeconds)
            {
                left.Add(round with { Position = path.To, SecondsLeft = round.SecondsLeft - deltaSeconds });
            }
        }

        return new HostileFireResolved(struck, targets, left, shipHits, hits);
    }

    /// <summary>Where the path meets the raised shield's ring or, with the shield down, the hull; null when it misses or the ship is destroyed.</summary>
    /// <param name="hull">The hull outline where the ship is now.</param>
    private static double? MeetsShip(Ship ship, Segment path, Polygon hull, ShieldParameters shield)
    {
        if (ship.IsDestroyed)
        {
            return null;
        }

        return ship.Shield.On ? path.EntersAt(new Circle(ship.Motion.Position, shield.Radius)) : path.EntersAt(hull);
    }
}
