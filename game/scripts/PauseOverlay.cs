using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The tactical pause on the HUD, shown only while the fight is paused: the world dims; a panel along the top, in
/// place of the portal line and the legend, names the keys and counts the targets left (left column) and lists the weapon slots (right
/// column); every target in view that is neither broken nor cloaked, and the player's ship (owner's hand test, 2026-12-09), gets a
/// mark with its hull in the field between the panel and the HUD (<see cref="TargetMarks"/>); T adds arrows at the field's edge to those out of view (<see cref="EdgeArrows"/>).
/// </summary>
public partial class PauseOverlay : Control
{
    private const float Margin = 16;

    private const float PanelInset = 12;

    private const float SlotColumn = 400;

    private const int TitleSize = 24;

    private const int LineSize = 14;

    private const int DetailSize = 13;

    private const float DetailIndent = 22;

    /// <summary>Pixels between the panel and the field where targets are marked.</summary>
    private const float FieldGap = 8;

    /// <summary>The bottom left corner kept clear of marks for the HUD (slots, energy and hull bars, Arena.tscn).</summary>
    private static readonly Vector2 HudCorner = new(352, 140);

    private static readonly Color Dim = new(0, 0, 0, 0.35f);

    private static readonly Color PanelFill = new(0.02f, 0.03f, 0.06f, 0.85f);

    private static readonly Color PanelEdge = new(0.3f, 0.5f, 0.7f);

    private static readonly Color TitleColor = new(1f, 0.85f, 0.3f);

    private static readonly Color ActiveColor = new(1f, 0.85f, 0.3f);

    private static readonly Color IdleColor = new(0.55f, 0.6f, 0.7f);

    private static readonly Color TextColor = new(0.85f, 0.9f, 1f);

    private Fight? _fight;

    private double _combinedFireFactor = 1;

    /// <summary>The key that shows or hides the arrows to targets out of view during the pause.</summary>
    private const Key OutOfViewKey = Key.T;

    /// <summary>
    /// Arrows to the targets out of view are drawn; off at the start of every fight (owner: showing all can turn
    /// into a mess), T in the pause switches it, and the choice holds for the rest of the fight.
    /// </summary>
    public bool ShowsOutOfView { get; private set; }

    /// <summary>The ship data, for the ship's mark: its hull's reach and full hull points. Set by the arena screen.</summary>
    public ShipParameters? Ship { get; set; }

    /// <summary>The label of the ship's mark while the overlay shows, or null without one; read by the pause check.</summary>
    public string? ShipMark => Visible && _fight is not null && Ship is not null ? PauseTexts.ShipName(_fight.Ship.Hull, Ship.HullPoints) : null;

    /// <summary>The targets the overlay may mark or point an arrow to while it shows: those neither broken nor cloaked; read by the stalker check.</summary>
    public IReadOnlyList<ITarget> Marked => Visible && _fight is not null ? [.. _fight.Targets.Where(target => !target.IsBroken && !target.IsCloaked)] : [];

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!Visible || inputEvent is not InputEventKey { Pressed: true, Echo: false } key || key.PhysicalKeycode != OutOfViewKey)
        {
            return;
        }

        ShowsOutOfView = !ShowsOutOfView;
        QueueRedraw();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Shows the overlay for a paused fight and hides it otherwise.</summary>
    public void Show(Fight? fight, double combinedFireFactor)
    {
        var paused = fight is { Paused: true };
        Visible = paused;
        if (!paused)
        {
            return;
        }

        _fight = fight;
        _combinedFireFactor = combinedFireFactor;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_fight is null)
        {
            return;
        }

        var screen = GetViewportRect();
        var font = ThemeDB.FallbackFont;
        var lineHeight = font.GetHeight(LineSize) + 2;

        // The slot column is the taller one: two lines a slot and the combined fire line.
        var slotLines = (2 * _fight.Armament.Slots.Count) + 1;
        var panelHeight = font.GetHeight(TitleSize) + (lineHeight * slotLines) + (2 * PanelInset) - lineHeight;
        var panel = new Rect2(Margin, Margin, screen.Size.X - (2 * Margin), panelHeight);
        var fieldTop = panel.End.Y + FieldGap;
        var field = new Rect2(0, fieldTop, screen.Size.X, screen.Size.Y - fieldTop);
        var hud = new Rect2(0, screen.Size.Y - HudCorner.Y, HudCorner);

        DrawRect(screen, Dim);
        var outOfView = DrawTargets(_fight, field, hud);
        DrawRect(panel, PanelFill);
        DrawRect(panel, PanelEdge, false, 1);
        var top = panel.Position + new Vector2(PanelInset, PanelInset);
        DrawKeys(_fight, outOfView, top, font, lineHeight);
        DrawSlots(_fight, top + new Vector2(SlotColumn, 0), font, lineHeight);
    }

    /// <summary>
    /// The targets that are neither broken nor cloaked, nearest first, so the nearest keep their labels in place; arrows to those out
    /// of view only while <see cref="ShowsOutOfView"/>. Tells how many are out of view.
    /// </summary>
    private int DrawTargets(Fight fight, Rect2 field, Rect2 hud)
    {
        var toScreen = GetViewport().GetCanvasTransform();
        var labels = new LabelBoard(this, field);
        labels.Reserve(hud);
        var marks = new TargetMarks(this, labels);
        var arrows = new EdgeArrows(this, field, hud, labels);
        var ship = fight.Ship.Motion.Position;
        var standing = Marked.OrderBy(target => (target.Position - ship).Length);
        var inView = new List<ITarget>();
        var outOfView = 0;
        var shipCenter = toScreen * ship.ToGodot();
        var shipRadius = (float)(Ship?.HullShape.Reach ?? 0) * toScreen.Scale.X;
        if (ShipMark is not null)
        {
            marks.Reserve(shipCenter, shipRadius);
        }

        // Marks and arrows take their places first, so no label covers one of them.
        foreach (var target in standing)
        {
            var center = toScreen * target.Position.ToGodot();
            if (InView(center, field, hud))
            {
                marks.Reserve(center, (float)target.Shape.Radius * toScreen.Scale.X);
                inView.Add(target);
            }
            else
            {
                outOfView++;
                if (ShowsOutOfView)
                {
                    arrows.Add(center, target, (target.Position - ship).Length);
                }
            }
        }

        arrows.Reserve();
        if (ShipMark is { } label && Ship is not null)
        {
            marks.Draw(shipCenter, shipRadius, fight.Ship.Hull / Ship.HullPoints, label);
        }

        foreach (var target in inView)
        {
            marks.Draw(toScreen * target.Position.ToGodot(), (float)target.Shape.Radius * toScreen.Scale.X, target);
        }

        arrows.Draw();
        return outOfView;
    }

    private static bool InView(Vector2 center, Rect2 field, Rect2 hud)
    {
        return field.HasPoint(center) && !hud.HasPoint(center);
    }

    /// <summary>The left column: title, the keys, the targets left.</summary>
    /// <param name="outOfView">How many targets left are out of view.</param>
    private void DrawKeys(Fight fight, int outOfView, Vector2 top, Font font, float lineHeight)
    {
        var y = top.Y + font.GetAscent(TitleSize);
        DrawString(font, new Vector2(top.X, y), PauseTexts.Title, HorizontalAlignment.Left, -1, TitleSize, TitleColor);
        string[] lines =
        [
            PauseTexts.ResumeKeys,
            PauseTexts.SlotKeys,
            PauseTexts.OutOfViewKey(ShowsOutOfView),
            PauseTexts.TargetsLeft(fight.Targets.Count(target => !target.IsBroken), fight.Targets.Count, outOfView, fight.Targets.Count(target => target.IsCloaked)),
        ];
        foreach (var line in lines)
        {
            y += lineHeight;
            DrawString(font, new Vector2(top.X, y), line, HorizontalAlignment.Left, -1, LineSize, TextColor);
        }
    }

    /// <summary>The right column: each slot with its details, then combined fire when both are active.</summary>
    private void DrawSlots(Fight fight, Vector2 top, Font font, float lineHeight)
    {
        var slots = fight.Armament.Slots;
        var active = fight.Armament.Active;
        var y = top.Y + font.GetAscent(LineSize);
        for (var index = 0; index < slots.Count; index++)
        {
            var isActive = active.Contains(index);
            var capped = Gunnery.IsCapped(slots[index], index, fight.Mines);
            var shellOut = ShellFlight.IsOut(fight.Shells, index);
            DrawString(font, new Vector2(top.X, y), PauseTexts.SlotLine(index, slots[index], isActive, capped, shellOut), HorizontalAlignment.Left, -1, LineSize, isActive ? ActiveColor : IdleColor);
            y += lineHeight;
            DrawString(font, new Vector2(top.X + DetailIndent, y), PauseTexts.SlotDetails(slots[index].Weapon), HorizontalAlignment.Left, -1, DetailSize, TextColor);
            y += lineHeight;
        }

        if (active.IsCombined)
        {
            DrawString(font, new Vector2(top.X, y), PauseTexts.CombinedFire(_combinedFireFactor), HorizontalAlignment.Left, -1, LineSize, ActiveColor);
        }
    }
}
