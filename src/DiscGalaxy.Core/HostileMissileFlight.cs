namespace DiscGalaxy.Core;

/// <summary>
/// Moves the targets' missiles for one step (decision 0047): each turns toward the player's ship, then flies on and
/// explodes where it first touches the ship's hull (or its raised shield's ring), an asteroid or the wall, or where it
/// is when its time runs out. The path is swept relative to the ship's own move, as a hostile round's is
/// (<see cref="HostileFire"/>). The blast takes its damage from the ship when it reaches it (<see cref="ShipReach"/>);
/// the raised shield takes it as it takes a round. It does nothing to the targets. A missile that meets the shield's
/// ring while Reflect runs flies back at its shooter as the ship's own (<see cref="ReflectParameters.Bounced(HostileMissile, Vec2, ITarget?)"/>).
/// </summary>
public static class HostileMissileFlight
{
    /// <param name="ship">The ship at the end of the step.</param>
    /// <param name="shipMove">How far the ship moved in the step.</param>
    /// <param name="targets">The fight's targets, for where Reflect sends a missile back.</param>
    public static HostileMissilesResolved Step(Ship ship, Vec2 shipMove, IReadOnlyList<HostileMissile> missiles, IReadOnlyList<ITarget> targets, ShipParameters parameters, ArenaLayout arena, double deltaSeconds)
    {
        var struck = ship;
        var hull = parameters.HullShape.Placed(ship.Motion.Position, ship.Motion.Heading);
        var reflect = ship.Signature.Reflecting(parameters.Signature);
        var flying = new List<HostileMissile>();
        var hits = new List<ShipHit>();
        var blasts = new List<Blast>();
        var reflected = new List<Missile>();
        var reflections = new List<RoundReflected>();
        foreach (var launched in missiles)
        {
            var missile = launched.Steered(ship.Motion.Position, deltaSeconds);
            var move = WarheadFlight.Advance(missile.Position, missile.Velocity, missile.SecondsLeft, [], arena, deltaSeconds);
            // Seen from the ship where it ends the step, up to where the missile stops or explodes anyway.
            var relative = new Segment(missile.Position + shipMove, move.Position);
            var met = ShipReach.Meets(struck, relative, hull, parameters.Shield, reflect is not null) is { } fraction ? relative.PointAt(fraction) : (Vec2?)null;
            if (met is { } ring && reflect is not null)
            {
                var back = reflect.Bounced(missile, ring, HostileFire.ShooterOf(missile.Shooter, targets));
                reflected.Add(back);
                reflections.Add(new RoundReflected(ring, missile.Shooter, back.Weapon.Damage));
                continue;
            }

            if (met is null && !move.Explodes)
            {
                flying.Add(missile with { Position = move.Position, SecondsLeft = missile.SecondsLeft - deltaSeconds });
                continue;
            }

            var blast = new Blast(met ?? move.Position, missile.Launcher.BlastRadius);
            blasts.Add(blast);
            if (ShipReach.Blast(struck, blast, hull, parameters.Shield) is { } point)
            {
                var hit = struck.Struck(missile.Launcher.Damage, point, parameters.Shield, missile.Attacker);
                struck = hit.Ship;
                hits.Add(hit.Hit);
            }
        }

        return new HostileMissilesResolved(struck, flying, hits, blasts) { Reflected = reflected, Reflections = reflections };
    }
}
