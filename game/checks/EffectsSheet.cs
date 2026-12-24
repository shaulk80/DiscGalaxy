using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// A sheet for a look at the weapons' effects (<see cref="EffectsCheck"/>), drawn by the style's painter on the
/// arena's background: the player's tracers and the hostile ones at the weights the data gives them (the gunship's a
/// fireball), muzzle flashes
/// as they fade, a beam that burns on what stopped it and one that fades at the end of its range, a wide beam burning on
/// two targets in its strip and one stopped by cover, a pulse as it fades, a missile with its exhaust trail, and a mine
/// arming, then armed through a blink, the same for a hostile mine, a beam between enemies warning, burning and put out by a rock, and a shell in its blast ring, just fired and armed.
/// </summary>
public partial class EffectsSheet : Node2D
{
    private const float ColumnWidth = 190;

    private const float TracerSpeed = 1100;

    /// <summary>Half the wide beam's strip in the weapon data (80 px across).</summary>
    private const float WideHalfWidth = 40;

    /// <summary>A pulse's strength as it fades: fresh, halfway, nearly gone.</summary>
    private static readonly float[] PulseStrengths = [1, 0.5f, 0.15f];

    /// <summary>Weights of the rounds in the data: a pirate's, the autocannon's, the practice turret's, a gunship's.</summary>
    private static readonly float[] Weights = [ShotWeight.Of(4), ShotWeight.Of(5), ShotWeight.Of(15), ShotWeight.Of(25)];

    /// <summary>A mine just laid, arming halfway, armed at the height of a blink, fading, and dark between blinks.</summary>
    private static readonly MineLook[] Mines =
    [
        new(new Vector2(60, 670), 0, 0, 55),
        new(new Vector2(140, 670), 0.5f, 0, 55),
        new(new Vector2(250, 670), 1, 1, 55),
        new(new Vector2(370, 670), 1, 0.4f, 55),
        new(new Vector2(460, 670), 1, 0, 55),
    ];

    /// <summary>A hostile mine just laid, arming halfway, armed at the height of a blink and dark between blinks; their trigger rings are smaller than in the enemy data so they fit the sheet.</summary>
    private static readonly MineLook[] HostileMines =
    [
        new(new Vector2(700, 480), 0, 0, 45),
        new(new Vector2(810, 480), 0.5f, 0, 45),
        new(new Vector2(920, 480), 1, 1, 45),
        new(new Vector2(1030, 480), 1, 0, 45),
    ];

    private static readonly CrossbeamPart CrossbeamValues = new(330, 0, 0, 0, 1, 2.5, 24, 12, FightSounds.Beam);

    /// <summary>A beam between enemies halfway through its warning, burning, and put out by a rock.</summary>
    private static readonly Crossbeam[] Crossbeams =
    [
        new(0, 1, new Segment(new Vec2(700, 330), new Vec2(840, 330)), 0.5, CrossbeamValues),
        new(0, 1, new Segment(new Vec2(860, 330), new Vec2(1000, 330)), 1, CrossbeamValues),
        new(0, 1, new Segment(new Vec2(1020, 330), new Vec2(1160, 330)), 1, CrossbeamValues, new Segment(new Vec2(1070, 330), new Vec2(1110, 330))),
    ];

    /// <summary>The siege cannon's shell just fired, and armed.</summary>
    private static readonly Shell[] Shells = [ShellAt(new Vec2(1150, 110), 0), ShellAt(new Vec2(930, 110), 1)];

    /// <summary>The flashes' ages, as shares of their time.</summary>
    private static readonly float[] FlashAges = [0, 0.35f, 0.7f];

    /// <summary>The flashes to draw in a row, each at several ages, worked out by the check.</summary>
    public IReadOnlyList<MuzzleFlash> Flashes { get; set; } = [];

    /// <summary>The missile trail to draw, worked out by the check; its missile is drawn at its last place.</summary>
    public IReadOnlyList<FadingMark> Puffs { get; set; } = [];

    public Missile? Missile { get; set; }

    public override void _Draw()
    {
        var painter = StylePainters.Current;
        DrawRect(GetViewportRect(), painter.Background);
        for (var column = 0; column < Weights.Length; column++)
        {
            var x = 140 + (column * ColumnWidth);
            painter.DrawRound(this, new Vector2(x, 70), new Vector2(TracerSpeed, 0), Weights[column]);
            painter.DrawHostileRound(this, new Vector2(x, 150), new Vector2(-TracerSpeed, -TracerSpeed * 0.3f), Weights[column]);
        }

        DrawFlashes(painter);
        painter.DrawBeam(this, new BeamView(new Vector2(100, 400), new Vector2(560, 400), true, 0, [], false, 1));
        painter.DrawBeam(this, new BeamView(new Vector2(700, 400), new Vector2(1150, 400), false, 0, [], false, 1));
        painter.DrawBeam(this, new BeamView(new Vector2(100, 490), new Vector2(360, 490), false, WideHalfWidth, [new Vector2(180, 470), new Vector2(290, 525)], false, 1));
        painter.DrawBeam(this, new BeamView(new Vector2(420, 490), new Vector2(620, 490), true, WideHalfWidth, [], false, 1));
        for (var row = 0; row < PulseStrengths.Length; row++)
        {
            var y = 560 + (row * 45);
            painter.DrawBeam(this, new BeamView(new Vector2(500, y), new Vector2(1150, y), row == 0, 0, [], true, PulseStrengths[row]));
        }
        foreach (var mine in Mines)
        {
            painter.DrawMine(this, mine);
        }

        foreach (var mine in HostileMines)
        {
            painter.DrawHostileMine(this, mine);
        }

        foreach (var beam in Crossbeams)
        {
            painter.DrawCrossbeam(this, beam);
        }

        foreach (var shell in Shells)
        {
            painter.DrawShell(this, shell);
        }

        foreach (var puff in Puffs)
        {
            painter.DrawExhaust(this, puff);
        }

        if (Missile is { } missile)
        {
            painter.DrawMissile(this, missile.Position.ToGodot(), missile.Velocity.ToGodot(), ShotWeight.Of(missile.Weapon.Damage));
        }
    }

    /// <summary>A shell with a blast of 90 px, smaller than in the weapon data so two fit the sheet, flying right.</summary>
    private static Shell ShellAt(Vec2 position, double age)
    {
        return new Shell(position, new Vec2(550, 0), age, 0, new ShellParameters(2.5, 20, 50, 90, 550, 1300, 0.25));
    }

    /// <summary>Each flash at its ages, side by side.</summary>
    private void DrawFlashes(StylePainter painter)
    {
        for (var group = 0; group < Flashes.Count; group++)
        {
            var flash = Flashes[group];
            for (var column = 0; column < FlashAges.Length; column++)
            {
                var place = new Vector2(120 + (column * 110) + (group * 380), 270);
                painter.DrawMuzzleFlash(this, place, flash with { Age = FlashAges[column] * flash.Duration });
            }
        }
    }
}
