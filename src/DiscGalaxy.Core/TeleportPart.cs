using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Changing its place by a jump: the "teleport" part of a phase in game/data/enemies (the Skarn marksman, decision 0060).
/// The enemy first recharges, circling the ship at its distance. Then it marks a spot near the ship
/// (<see cref="TeleportSpots"/>) and brakes; when the mark's time is up, it stands on the spot, at rest with its nose on
/// the ship, and the phase is over, a success. Jumps come in series, whatever the enemy does between them: only the first
/// waits for the long recharge. It never lands on the ship: when the ship is on the spot by then, it marks another one.
/// Missiles lose their lock on it as it lands (<see cref="Enemy.ShakesLocks"/>), and with an <see cref="Evade"/> it
/// jumps early to get away from one; a hit does not bring a jump on.
/// </summary>
/// <param name="Distance">Pixels from the ship it circles at, and at which a spot to the ship's left or right lies from where the ship will be at the landing if it flies straight on.</param>
/// <param name="Recharge">Seconds from the start of the phase until it can mark the first spot of a series.</param>
/// <param name="MarkSeconds">Seconds the mark shows before the enemy lands on it.</param>
/// <param name="ShipRoom">It does not land with the ship's center within this many pixels of the spot; below both distances.</param>
/// <param name="Lead">Radians round the ship that the point it flies to lies ahead of it while it recharges.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship as it flies, and its spot from asteroids and the wall.</param>
/// <param name="VerticalDistance">Pixels at which a spot above or below the ship lies; the spots between lie on the ellipse through both, so they can all be in a view that is wider than high. Left out, <paramref name="Distance"/>.</param>
/// <param name="Series">Jumps in a series; left out, 1.</param>
/// <param name="QuickRecharge">Seconds of recharge between two jumps of a series.</param>
/// <param name="Evade">How it gets away from missiles; left out, it does not jump early.</param>
/// <param name="Sound">The id in game/data/sounds.json of the sound of the mark, heard from the spot; left out, it is silent.</param>
/// <param name="JumpSound">The id of the sound of the landing; left out, it is silent.</param>
/// <param name="Spacing">Pixels between its center and that of another of its kind below which it flies aside as it recharges, so two do not fly as one; left out, it does not.</param>
public sealed record TeleportPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("recharge"), JsonRequired] double Recharge,
    [property: JsonPropertyName("markSeconds"), JsonRequired] double MarkSeconds,
    [property: JsonPropertyName("shipRoom"), JsonRequired] double ShipRoom,
    [property: JsonPropertyName("lead"), JsonRequired] double Lead,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("verticalDistance")] double? VerticalDistance = null,
    [property: JsonPropertyName("series")] int Series = 1,
    [property: JsonPropertyName("quickRecharge")] double QuickRecharge = 0,
    [property: JsonPropertyName("evade")] TeleportEvadeParameters? Evade = null,
    [property: JsonPropertyName("sound")] string? Sound = null,
    [property: JsonPropertyName("jumpSound")] string? JumpSound = null,
    [property: JsonPropertyName("spacing")] double Spacing = 0) : IPhasePart
{
    /// <summary>Marks a spot too once it has recharged or has to get away, counts the jump once the mark's time is up, and marks another spot when the ship is on it then.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var phase = enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds };
        if (phase.Jump.Spot is not { } spot)
        {
            return Recharged(enemy, phase, around);
        }

        if (phase.Seconds < phase.Jump.MarkSeconds)
        {
            return phase;
        }

        var isTaken = (around.Ship.Position - spot).Length < ShipRoom;
        return isTaken
            ? Marked(enemy, phase, phase.Jump.MarkSeconds, around)
            : phase with { Jump = phase.Jump with { Done = phase.Jump.Done + 1, Landed = true } };
    }

    /// <summary>A success as it lands (<see cref="Leaving"/>).</summary>
    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return enemy.Phase.Jump.Landed ? PhaseOutcome.Success : PhaseOutcome.Going;
    }

    /// <summary>At rest on its spot, nose on the ship.</summary>
    public ShipState Leaving(Enemy enemy, Surroundings around)
    {
        return enemy.Phase.Jump.Spot is { } spot ? new ShipState(spot, Vec2.Zero, (around.Ship.Position - spot).Angle) : enemy.Motion;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase.Jump.Spot is null
            ? Circling.Steer(enemy, Distance, Lead, Clearance, Spacing, around, deltaSeconds)
            : EnemyPilot.Turned(enemy, around.Ship.Position - enemy.Position, deltaSeconds) with { Brake = 1 };
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.Positive($"{name}.recharge", Recharge)
            ?? DataChecks.Positive($"{name}.markSeconds", MarkSeconds)
            ?? DataChecks.Positive($"{name}.shipRoom", ShipRoom)
            ?? (ShipRoom < Distance ? null : $"'{name}.shipRoom' must be below 'distance'.")
            ?? (VerticalDistance is { } vertical ? DataChecks.Positive($"{name}.verticalDistance", vertical) : null)
            ?? (ShipRoom < (VerticalDistance ?? Distance) ? null : $"'{name}.shipRoom' must be below 'verticalDistance'.")
            ?? Circling.LeadError($"{name}.lead", Lead)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.AtLeast($"{name}.series", Series, 1)
            ?? DataChecks.NonNegative($"{name}.quickRecharge", QuickRecharge)
            ?? Evade?.Error($"{name}.evade")
            ?? (Sound is null ? null : DataChecks.Text($"{name}.sound", Sound))
            ?? (JumpSound is null ? null : DataChecks.Text($"{name}.jumpSound", JumpSound))
            ?? DataChecks.NonNegative($"{name}.spacing", Spacing);
    }

    /// <summary>From the ship to its spot on the side given by the angle, which runs round the ellipse.</summary>
    internal Vec2 Offset(double angle)
    {
        var side = Vec2.FromAngle(angle);
        return new Vec2(side.X * Distance, side.Y * (VerticalDistance ?? Distance));
    }

    /// <summary>The phase while no spot is marked: a mark once the recharge is over, a quicker one when a missile comes, else the same.</summary>
    private PhaseState Recharged(Enemy enemy, PhaseState phase, Surroundings around)
    {
        if (Evade is { } evade && HasToEscape(enemy, evade, around))
        {
            var escaping = Marked(enemy, phase, evade.MarkSeconds, around);
            return escaping.Jump.Spot is null ? phase : escaping with { Jump = escaping.Jump with { EscapedAt = around.Seconds } };
        }

        var isMidSeries = phase.Jump.Done > 0 && phase.Jump.Done < Series;
        return phase.Seconds >= (isMidSeries ? QuickRecharge : Recharge) ? Marked(enemy, phase, MarkSeconds, around) : phase;
    }

    /// <summary>True when it noticed a missile locked on it and has not got away from one for its cooldown.</summary>
    private static bool HasToEscape(Enemy enemy, TeleportEvadeParameters evade, Surroundings around)
    {
        var isReady = enemy.Phase.Jump.EscapedAt is not { } escaped || around.Seconds - escaped >= evade.Cooldown;
        return isReady && MissileWatch.AtSelf(enemy, around, evade.MissileReaction) is not null;
    }

    /// <summary>The start of a mark on a new spot, the first of a new series after a full one. Without a free spot it keeps what it has and tries again.</summary>
    private PhaseState Marked(Enemy enemy, PhaseState phase, double markSeconds, Surroundings around)
    {
        if ((TeleportSpots.Choose(enemy, this, markSeconds, around) ?? phase.Jump.Spot) is not { } spot)
        {
            return phase;
        }

        var done = phase.Jump.Done < Series ? phase.Jump.Done : 0;
        return phase with { Seconds = 0, Jump = phase.Jump with { Spot = spot, MarkSeconds = markSeconds, Done = done } };
    }
}
