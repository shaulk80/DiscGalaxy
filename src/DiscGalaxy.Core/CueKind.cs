namespace DiscGalaxy.Core;

/// <summary>What a fight step started or ended, besides the shots and hits it reports on their own (<see cref="FightCue"/>).</summary>
public enum CueKind
{
    /// <summary>The ship's beam began to burn in this step.</summary>
    BeamStart,

    /// <summary>The ship's beam burned in the last step and not in this one: the button was released, the bar ran dry, or the fight was decided.</summary>
    BeamStop,

    /// <summary>A target began its signal before an attack: a gun's wind-up, or a raider's signal before its rush.</summary>
    WindUp,

    /// <summary>A target's gun fired the first round of its burst.</summary>
    Burst,

    /// <summary>A mender's link to its patient came on (<see cref="Mending"/>).</summary>
    MendStart,

    /// <summary>A target's cloak came on (<see cref="CloakParameters"/>).</summary>
    CloakOn,

    /// <summary>A target's cloak went off: it ran out, a hit broke it, or the target began to warn of an attack.</summary>
    CloakOff,

    /// <summary>A target marked the spot it will teleport to (<see cref="TeleportPart"/>).</summary>
    TeleportMark,

    /// <summary>A target left its place by a teleport.</summary>
    TeleportOut,

    /// <summary>The target that left its place landed on its spot, in the same step.</summary>
    TeleportIn,

    /// <summary>The ship's afterburner began to burn in this step.</summary>
    AfterburnerStart,

    /// <summary>The ship's afterburner burned in the last step and not in this one: the key was released, the bar ran dry, or the fight was decided.</summary>
    AfterburnerStop,

    /// <summary>The ship got into the heat of the arena's star (<see cref="Star"/>).</summary>
    HeatStart,

    /// <summary>The ship left the star's heat, or the fight was decided while it was in it.</summary>
    HeatStop,

    /// <summary>The ship's shield came up in this step.</summary>
    ShieldUp,

    /// <summary>The ship started a dash in this step.</summary>
    Dash,

    /// <summary>The ship's Overcharge started in this step.</summary>
    OverchargeStart,

    /// <summary>The ship's Overcharge ran out in this step, so its recharge stops for a while.</summary>
    OverchargeEnd,

    /// <summary>The ship's Ram started its lunge in this step.</summary>
    RamStart,

    /// <summary>The ship's Reflect raised its reflecting shield in this step.</summary>
    ReflectStart,

    /// <summary>The exit portal opened in this step.</summary>
    PortalOpen,

    /// <summary>The ship began to charge in the open exit portal.</summary>
    PortalChargeStart,

    /// <summary>The ship's charge in the exit portal ended before it left: it flew out, a hit started it again, or the fight was decided.</summary>
    PortalChargeStop,

    /// <summary>The ship's charge was full: it left the fight through the exit portal.</summary>
    PortalJump,
}
