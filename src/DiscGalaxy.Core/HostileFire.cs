namespace DiscGalaxy.Core;

/// <summary>
/// The targets' side of a fight step: each target's gun steps toward the ship (<see cref="ITarget.Aimed"/>; the
/// practice turrets and the enemies have guns), then the hostile rounds fly. A round's path is checked as a swept segment against the asteroids, the wall and the
/// ship: its hull outline, or the shield's ring while the shield is up (<see cref="ShieldParameters.Radius"/>), so
/// a shielded hit stops at the ring. Against the ship it is swept relative to the ship's own move in the step, so a
/// fast ship cannot slip through a round between two frames. The first thing on the path stops it. Hostile rounds
/// pass through targets. A round that meets the ship strikes it (<see cref="Ship.Struck"/>), unless Reflect runs
/// (decision 0035): then the round meets the shield's ring, raised or not, and flies back at its shooter as the ship's
/// own (<see cref="ReflectParameters.Bounced"/>), and the ship takes nothing from it.
/// The shells the targets' mortars lob are only handed on (<see cref="HostileFireResolved.Lobbed"/>); <see cref="MortarFire"/>
/// flies them. So are the missiles their launchers launch (<see cref="HostileFireResolved.Launched"/>), for <see cref="HostileMissileFlight"/>,
/// the mines their layers lay (<see cref="HostileFireResolved.Laid"/>), for <see cref="HostileMineField"/>, and the
/// branches their throwers throw (<see cref="HostileFireResolved.Thrown"/>), for <see cref="HostileBranchFlight"/>.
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
        var lobbed = new List<MortarShell>();
        var launched = new List<HostileMissile>();
        var laid = new List<HostileMine>();
        var thrown = new List<HostileBranch>();
        var bursts = new List<FightCue>();
        for (var index = 0; index < targets.Count; index++)
        {
            var shot = targets[index].Aimed(ship.Motion, deltaSeconds);
            armed.Add(shot.Target);
            if (shot.Round is { } fresh)
            {
                var round = fresh with { Source = shot.Target.Source(ShipAttack.Gun), Shooter = index };
                flying.Add(round);
                fired.Add(new FiredShot(round.Position, shot.Direction, WeaponKind.Cannon, index, round.Damage, Sound: shot.Target.ShotSound));
            }
            else if (shot.Shell is { } shell)
            {
                lobbed.Add(shell with { Spot = Inside(shell.Spot, arena) });
                fired.Add(new FiredShot(shell.From, shot.Direction, WeaponKind.Shell, index, shell.Weapon.Damage, Sound: shell.Weapon.Sound));
            }
            else if (shot.Missile is { } missile)
            {
                launched.Add(missile with { Shooter = index });
                fired.Add(new FiredShot(missile.Position, shot.Direction, WeaponKind.Missile, index, missile.Launcher.Damage, Sound: missile.Launcher.Sound));
            }
            else if (shot.Mine is { } mine)
            {
                laid.Add(mine with { Shooter = index });
                fired.Add(new FiredShot(mine.Position, shot.Direction, WeaponKind.Mine, index, mine.Layer.Damage, Sound: mine.Layer.Sound));
            }
            else if (shot.Branch is { } branch)
            {
                thrown.Add(branch with { Shooter = index });
                fired.Add(new FiredShot(shot.Target.Position, shot.Direction, WeaponKind.Shell, index, branch.Thrower.Damage, Sound: branch.Thrower.Sound));
            }

            if (shot.OpensBurst)
            {
                bursts.Add(new FightCue(CueKind.Burst, fired[^1].Position, index));
            }
        }

        return Fly(ship, shipMove, armed, flying, parameters, arena, deltaSeconds) with { Fired = fired, Lobbed = lobbed, Launched = launched, Laid = laid, Thrown = thrown, Bursts = bursts };
    }

    /// <summary>The spot pulled in to the wall, where a ship that flies at the wall stops.</summary>
    private static Vec2 Inside(Vec2 spot, ArenaLayout arena)
    {
        return spot.Length <= arena.Radius ? spot : spot * (arena.Radius / spot.Length);
    }

    private static HostileFireResolved Fly(Ship ship, Vec2 shipMove, IReadOnlyList<ITarget> targets, IReadOnlyList<Round> rounds, ShipParameters parameters, ArenaLayout arena, double deltaSeconds)
    {
        var struck = ship;
        var hull = parameters.HullShape.Placed(ship.Motion.Position, ship.Motion.Heading);
        var reflect = ship.Signature.Reflecting(parameters.Signature);
        var left = new List<Round>();
        var shipHits = new List<ShipHit>();
        var hits = new List<ShotHit>();
        var reflected = new List<Round>();
        var reflections = new List<RoundReflected>();
        foreach (var round in rounds)
        {
            var path = new Segment(round.Position, round.Position + (round.Velocity * Math.Min(deltaSeconds, round.SecondsLeft)));
            var cover = ShotImpacts.First(path, [], arena);
            // Seen from the ship where it ends the step: the round started where it was, plus the ship's move.
            var relative = path with { From = path.From + shipMove };
            if (ShipReach.Meets(struck, relative, hull, parameters.Shield, reflect is not null) is { } fraction && (cover is null || fraction <= cover.Value.Fraction))
            {
                var point = relative.PointAt(fraction);
                if (reflect is not null)
                {
                    var back = reflect.Bounced(round, point, ShooterOf(round.Shooter, targets));
                    reflected.Add(back);
                    reflections.Add(new RoundReflected(point, round.Shooter, back.Damage));
                    continue;
                }

                var hit = struck.Struck(round.Damage, point, parameters.Shield, round.Source);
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

        return new HostileFireResolved(struck, targets, left, shipHits, hits) { Reflected = reflected, Reflections = reflections };
    }

    /// <summary>The target that fired a round or a missile, as it is now; null when the shot names none the fight has.</summary>
    internal static ITarget? ShooterOf(int? shooter, IReadOnlyList<ITarget> targets)
    {
        return shooter is { } index && index >= 0 && index < targets.Count ? targets[index] : null;
    }
}
