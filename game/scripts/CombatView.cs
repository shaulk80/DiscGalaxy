using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws what the fight puts in the arena besides the ship: the ship's mines, the practice drones and turrets, the
/// enemy ships, the rounds, shells and missiles in flight with their locks and exhaust trails, the hostile rounds, missiles and thrown branches, the hostile mortars' shells and marked spots, the hostile mines, the muzzle flashes, the
/// beams, the hits (sparks, and ripples on the enemies' shields), the blasts' shockwaves, the flames of the star's heat and the dust of an impact on the planet, a raider's discharge ring,
/// and the targets and the ship bursting and breaking up. Under it all lie the exit portal and the pickups, which pulse
/// on the view's own clock (it stops in the tactical pause, like the effects); a pickup flashes when the ship takes
/// one, the portal when the ship jumps out through it, and an enemy's teleport where it left and where it lands, on its marked spot.
/// </summary>
public partial class CombatView : Node2D
{
    private readonly StylePainter _painter = StylePainters.Current;

    private readonly HitEffects _effects = new();

    private readonly ShotEffects _shots = new();

    private Fight? _fight;

    private IReadOnlyList<BeamTrace> _beams = [];

    private IReadOnlyList<int> _lockPreview = [];

    private List<PickupFlash> _pickupFlashes = [];

    private List<FadingMark> _teleportFlashes = [];

    /// <summary>Seconds since the ship jumped out through the portal; null before the jump and once its flash is gone.</summary>
    private double? _jumpAge;

    /// <summary>Seconds this view has run, the tactical pause left out; the pickups pulse with it.</summary>
    private double _clock;

    /// <summary>The ship's hull from the ship data, for its wreck: its outline and its sprite; null until the fight began.</summary>
    public ShipParameters? ShipHull { get; set; }

    /// <summary>Which surface the arena's planet has, for the color of its dust.</summary>
    public int PlanetSurface { get; set; }

    /// <param name="step">The last step: the fight, its shots, its hits, its beams (each from the ship to where it stopped) and its blasts.</param>
    /// <param name="lockPreview">The targets the missiles would lock if launched now; empty for none.</param>
    /// <param name="stepSeconds">How long the step ran, for the missiles' exhaust; 0 for a fight that did not move.</param>
    public void Show(FightStep step, IReadOnlyList<int> lockPreview, double stepSeconds)
    {
        _fight = step.Fight;
        _beams = [.. step.Beams.Where(beam => !beam.Pulse)];
        foreach (var pulse in step.Beams.Where(beam => beam.Pulse))
        {
            _shots.AddPulse(pulse, step.Fight.Ship.Motion.Position);
        }

        _lockPreview = lockPreview;
        foreach (var shot in step.Fired)
        {
            _shots.Add(shot, step.Fight.Ship.Motion.Position, step.Fight.Targets);
        }

        if (stepSeconds > 0)
        {
            _shots.AddExhaust(step.Fight.Missiles, step.Fight.HostileMissiles, stepSeconds);
        }

        foreach (var hit in step.Hits)
        {
            _effects.Add(hit, step.Fight.Targets);
        }

        foreach (var blast in step.Blasts)
        {
            _effects.Add(blast);
        }

        foreach (var shot in step.ShotDown)
        {
            _effects.AddShotDown(shot);
        }

        foreach (var hit in step.Rams)
        {
            _effects.Add(hit, step.Fight.Targets);
        }

        foreach (var crash in step.Crashes)
        {
            _effects.AddCrash(crash, step.Fight.Targets);
        }

        foreach (var burn in step.Burns)
        {
            _effects.AddBurn(burn, step.Fight.Targets);
        }

        foreach (var striker in step.Strikers)
        {
            _effects.AddStrike(striker);
        }

        if (ShipHull is { } shipHull)
        {
            foreach (var hit in step.ShipHits)
            {
                _effects.Add(hit, step.Fight.Ship, shipHull);
            }
        }

        foreach (var taken in step.Taken)
        {
            var radius = (float)step.Fight.Pickups[taken.Index].Shape.Radius;
            _pickupFlashes.Add(new PickupFlash(taken.Position.ToGodot(), radius, taken.Kind, 0));
        }

        foreach (var cue in step.Cues.Where(cue => cue.Kind is CueKind.TeleportOut or CueKind.TeleportIn))
        {
            AddTeleportFlash(cue, step.Fight.Targets);
        }

        if (step.Cues.Any(cue => cue.Kind == CueKind.PortalJump))
        {
            _jumpAge = 0;
        }

        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        var pulsing = _fight is { Pickups.Count: > 0 } or { Portal: not null };
        if (_effects.IsEmpty && _shots.IsEmpty && _pickupFlashes.Count == 0 && _teleportFlashes.Count == 0 && !pulsing)
        {
            return;
        }

        if (_jumpAge is { } age)
        {
            _jumpAge = age + delta < PortalArt.JumpSeconds ? age + delta : null;
        }

        _effects.Advance(delta);
        _shots.Advance(delta);
        _pickupFlashes = [.. _pickupFlashes.Select(flash => flash with { Age = flash.Age + delta }).Where(flash => flash.Age < PickupArt.FlashSeconds)];
        _teleportFlashes = [.. _teleportFlashes.Select(flash => flash with { Age = flash.Age + delta }).Where(flash => flash.Progress < 1)];
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_fight is null)
        {
            return;
        }

        DrawPortal(_fight);
        DrawPickups(_fight);
        foreach (var mine in _fight.Mines)
        {
            _painter.DrawMine(this, MineLook.Of(mine));
        }

        foreach (var mine in _fight.HostileMines)
        {
            _painter.DrawHostileMine(this, MineLook.Of(mine));
        }

        // The marked spots lie on the ground of the arena, under the ships; the shells fly over everything.
        foreach (var shell in _fight.HostileShells)
        {
            _painter.DrawMortarMark(this, shell);
        }

        foreach (var mark in TeleportMark.Of(_fight.Targets))
        {
            _painter.DrawTeleportMark(this, mark);
        }

        foreach (var flash in _teleportFlashes)
        {
            _painter.DrawTeleportFlash(this, flash);
        }

        DrawTargets(_fight);
        DrawShots(_fight);
        foreach (var shell in _fight.HostileShells)
        {
            _painter.DrawMortarShell(this, shell);
        }

        foreach (var burn in _effects.Arena.Burns)
        {
            _painter.DrawBurn(this, burn);
        }

        var dustColor = ArtStore.Current.Planet.SurfaceAt(PlanetSurface).Dust.ToGodot();
        foreach (var dust in _effects.Arena.Dust)
        {
            _painter.DrawDust(this, dust, dustColor);
        }

        // A burst covers its wreck while the hull turns into pieces, then clears to show them.
        foreach (var wreck in _effects.Wrecks)
        {
            _painter.DrawWreck(this, wreck);
        }

        foreach (var explosion in _effects.Explosions)
        {
            _painter.DrawExplosion(this, explosion);
        }

        foreach (var spark in _effects.Sparks)
        {
            _painter.DrawSpark(this, spark);
        }

        foreach (var blast in _effects.Blasts)
        {
            _painter.DrawBlast(this, blast);
        }
    }

    /// <summary>A flash as wide as the target that left the cue's place or landed there.</summary>
    private void AddTeleportFlash(FightCue cue, IReadOnlyList<ITarget> targets)
    {
        if (cue.Source is { } index && index < targets.Count)
        {
            _teleportFlashes.Add(new FadingMark(cue.Position.ToGodot(), (float)targets[index].Shape.Radius, 0, ArtStore.Current.Teleport.FlashSeconds));
        }
    }

    /// <summary>The exit portal, closed, open or charging, and the flash of the ship's jump; nothing when the arena has none.</summary>
    private void DrawPortal(Fight fight)
    {
        if (fight.Portal is not { } portal)
        {
            return;
        }

        _painter.DrawPortal(this, portal, (float)_clock);
        if (_jumpAge is { } age)
        {
            _painter.DrawPortalJump(this, portal.Shape.Center.ToGodot(), (float)portal.Shape.Radius, (float)(age / PortalArt.JumpSeconds));
        }
    }

    /// <summary>The pickups, ready or on their way back, and the flashes of those just taken.</summary>
    private void DrawPickups(Fight fight)
    {
        foreach (var pickup in fight.Pickups)
        {
            _painter.DrawPickup(this, pickup, (float)_clock);
        }

        foreach (var flash in _pickupFlashes)
        {
            _painter.DrawPickupFlash(this, flash);
        }
    }

    /// <summary>
    /// The exhaust trails under the missiles, then the shells in their blast rings, the rounds as tracers, the beams from the turret's muzzle and the
    /// muzzle flashes, each at the muzzle of the ship or target that fired, where it is now.
    /// </summary>
    private void DrawShots(Fight fight)
    {
        foreach (var puff in _shots.Puffs)
        {
            _painter.DrawExhaust(this, puff);
        }

        foreach (var missile in fight.Missiles)
        {
            _painter.DrawMissile(this, missile.Position.ToGodot(), missile.Velocity.ToGodot(), ShotWeight.Of(missile.Weapon.Damage));
        }

        foreach (var missile in fight.HostileMissiles)
        {
            _painter.DrawHostileMissile(this, missile);
        }

        foreach (var branch in fight.HostileBranches)
        {
            _painter.DrawHostileBranch(this, branch.Position.ToGodot(), (float)branch.Thrower.Radius, 1, (float)_clock);
        }

        foreach (var shell in fight.Shells)
        {
            _painter.DrawShell(this, shell);
        }

        foreach (var round in fight.Rounds)
        {
            _painter.DrawRound(this, round.Position.ToGodot(), round.Velocity.ToGodot(), ShotWeight.Of(round.Damage));
        }

        foreach (var round in fight.HostileRounds)
        {
            _painter.DrawHostileRound(this, round.Position.ToGodot(), round.Velocity.ToGodot(), ShotWeight.Of(round.Damage));
        }

        foreach (var beam in _beams)
        {
            _painter.DrawBeam(this, View(beam, beam.Ray.From.ToGodot(), 1));
        }

        var ship = fight.Ship.Motion.Position.ToGodot();
        foreach (var pulse in _shots.Pulses)
        {
            _painter.DrawBeam(this, View(pulse.Trace, ship + pulse.Offset, 1 - pulse.Progress));
        }

        foreach (var flash in _shots.Flashes)
        {
            var shooter = flash.Shooter is { } index && index < fight.Targets.Count ? fight.Targets[index].Position : fight.Ship.Motion.Position;
            _painter.DrawMuzzleFlash(this, shooter.ToGodot() + flash.Offset, flash);
        }
    }

    /// <summary>A beam as the painter draws it, from the muzzle at the tip of the turret at <paramref name="pod"/>.</summary>
    private static BeamView View(BeamTrace beam, Vector2 pod, float strength)
    {
        var to = beam.Ray.To.ToGodot();
        var muzzle = pod + (pod.DirectionTo(to) * Mathf.Min(StylePainter.TurretReach, pod.DistanceTo(to)));
        return new BeamView(muzzle, to, beam.Stopped, (float)beam.Width / 2, [.. beam.Burns.Select(burn => burn.ToGodot())], beam.Pulse, strength);
    }

    /// <summary>
    /// The targets that are not broken, each with a lock mark when a missile in flight homes on it or the next launch
    /// would; a turret's gun aimed at the ship, an enemy's shield over its nose, its nose glowing before its burst and
    /// a raider's discharge ring. The menders' links lie over them all, so they show between two hulls that touch.
    /// </summary>
    private void DrawTargets(Fight fight)
    {
        var locked = new HashSet<int>();
        foreach (var missile in fight.Missiles)
        {
            if (missile.Target is { } target)
            {
                locked.Add(target);
            }
        }

        var links = Mending.Links(fight.Targets);
        for (var index = 0; index < fight.Targets.Count; index++)
        {
            var target = fight.Targets[index];
            if (target.IsBroken)
            {
                continue;
            }

            var center = target.Position.ToGodot();
            var radius = (float)target.Shape.Radius;
            if (target is Enemy enemy)
            {
                DrawEnemy(enemy, center, radius, index, links.Any(link => link.Patient == index), BranchScreen.Held(enemy, index, fight.HostileBranches));
            }
            else
            {
                _painter.DrawDrone(this, center, radius, (float)target.Condition, _effects.IsFlashing(index), target is Drone { Placement.Gun: not null });
            }

            if (target is Drone { Placement.Gun: not null })
            {
                var aim = (fight.Ship.Motion.Position - target.Position).ToGodot().Normalized();
                _painter.DrawGun(this, center, radius, aim, (float)target.WindUpFraction);
            }

            // A mark would give a cloaked enemy away; the missile that follows it still shows the way.
            if (!target.IsCloaked && (locked.Contains(index) || _lockPreview.Contains(index)))
            {
                _painter.DrawLock(this, center, radius, locked.Contains(index));
            }
        }

        foreach (var link in links)
        {
            _painter.DrawMendLink(this, fight.Targets[link.Mender].Position.ToGodot(), fight.Targets[link.Patient].Position.ToGodot(), (float)_clock);
        }
    }

    /// <summary>A cloaked enemy is only the flash of its cloak here (<see cref="CloakLayer"/> draws the rest), any other its hull with what it carries and warns of.</summary>
    /// <param name="mended">A mender's link is on it.</param>
    /// <param name="guard">The spinning branch it holds in front of it, which grows brighter through the wind-up; null for none.</param>
    private void DrawEnemy(Enemy enemy, Vector2 center, float radius, int index, bool mended, BranchScreen? guard)
    {
        var outline = enemy.Outline.Corners.Select(corner => corner.ToGodot()).ToArray();
        if (!enemy.IsCloaked)
        {
            DrawHull(enemy, outline, center, radius, index, mended, guard);
        }

        if (CloakArt.Flash(enemy) is var flash and > 0)
        {
            _painter.DrawCloakFlash(this, outline, flash);
        }
    }

    private void DrawHull(Enemy enemy, Vector2[] outline, Vector2 center, float radius, int index, bool mended, BranchScreen? guard)
    {
        var heading = (float)enemy.Motion.Heading;
        _painter.DrawEnemy(this, enemy.Kind.Id, outline, center, heading, radius, (float)enemy.Condition, _effects.IsFlashing(index), enemy.Repairing || mended);
        if (enemy.Kind.FrontShield is { } shield)
        {
            var hullShield = new HullShield(center, heading, (float)shield.HalfAngle, enemy.Kind.HullShape);
            _painter.DrawFrontShield(this, hullShield, _effects.IsShieldFlashing(index));
            foreach (var ripple in _effects.Ripples.On(index))
            {
                _painter.DrawHullShieldRipple(this, hullShield, ripple);
            }
        }

        if (enemy.WindUpFraction > 0 && enemy.Kind.FiresToAnySide)
        {
            _painter.DrawHullGlow(this, enemy.MuzzlePoint.ToGodot(), radius, (float)enemy.WindUpFraction);
        }
        else if (enemy.WindUpFraction > 0)
        {
            var aimLine = (float?)enemy.Kind.AimLine;
            _painter.DrawNoseGlow(this, enemy.NosePoint.ToGodot(), Vector2.Right.Rotated(heading), radius, (float)enemy.WindUpFraction, aimLine);
        }

        if (guard is { } held)
        {
            var strength = Mathf.Lerp((float)ArtStore.Current.HostileBranch.HeldStrength, 1, (float)enemy.WindUpFraction);
            _painter.DrawHostileBranch(this, held.Shape.Center.ToGodot(), (float)held.Shape.Radius, strength, (float)_clock);
        }

        if (_effects.DischargeProgress(index) is { } progress && enemy.Kind.StrikeRadius is { } strikeRadius)
        {
            _painter.DrawDischarge(this, center, (float)strikeRadius, progress);
        }
    }
}
