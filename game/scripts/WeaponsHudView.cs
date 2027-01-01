using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The weapon slots on the HUD, side by side: each box shows its key, its weapon and a reload bar that fills as it
/// reloads (red for a beam that ran dry), and a mine layer its mines out of its cap (red at the cap). Active slots are bright, the others dim; above the boxes a line says when
/// combined fire costs extra energy.
/// </summary>
public partial class WeaponsHudView : Control
{
    private const float Gap = 8;

    private const float HeaderHeight = 18;

    private const float ReloadBarHeight = 4;

    private const float TextInset = 6;

    private const int FontSize = 14;

    private static readonly Color ActiveColor = new(1f, 0.85f, 0.3f);

    private static readonly Color IdleColor = new(0.35f, 0.4f, 0.5f);

    private static readonly Color ActiveFill = new(1f, 0.85f, 0.3f, 0.12f);

    private static readonly Color LoadedColor = new(0.3f, 0.75f, 1f);

    private static readonly Color DryColor = new(1f, 0.3f, 0.25f);

    private static readonly Color TextColor = new(0.85f, 0.9f, 1f);

    private IReadOnlyList<WeaponSlot> _slots = [];

    private ActiveSlots _active = ActiveSlots.First;

    private double _combinedFireFactor = 1;

    private IReadOnlyList<Mine> _mines = [];

    /// <summary>The active set shown now; read by the gunnery check.</summary>
    public ActiveSlots ActiveShown => _active;

    /// <param name="mines">The ship's mines out, for a mine layer's count of them (decision 0038).</param>
    public void SetArmament(Armament armament, IReadOnlyList<Mine> mines, double combinedFireFactor)
    {
        _slots = armament.Slots;
        _active = armament.Active;
        _mines = mines;
        _combinedFireFactor = combinedFireFactor;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_slots.Count == 0)
        {
            return;
        }

        var font = ThemeDB.FallbackFont;
        if (_active.IsCombined)
        {
            var header = PauseTexts.CombinedFireHeader(_combinedFireFactor);
            HudShade.Draw(this, new Rect2(0, 0, font.GetStringSize(header, HorizontalAlignment.Left, -1, FontSize).X, HeaderHeight));
            DrawString(font, new Vector2(0, font.GetAscent(FontSize)), header, HorizontalAlignment.Left, -1, FontSize, ActiveColor);
        }

        var width = (Size.X - (Gap * (_slots.Count - 1))) / _slots.Count;
        for (var index = 0; index < _slots.Count; index++)
        {
            var box = new Rect2((width + Gap) * index, HeaderHeight, width, Size.Y - HeaderHeight);
            DrawSlot(font, box, index);
        }
    }

    private void DrawSlot(Font font, Rect2 box, int index)
    {
        var slot = _slots[index];
        var active = _active.Contains(index);
        HudShade.Draw(this, box);
        if (active)
        {
            DrawRect(box, ActiveFill);
        }

        DrawRect(box, active ? ActiveColor : IdleColor, false, active ? 2 : 1);
        var label = $"{index + 1}  {slot.Weapon.Name}";
        var baseline = box.Position + new Vector2(TextInset, ((box.Size.Y - ReloadBarHeight + font.GetAscent(FontSize)) / 2) - 1);
        DrawString(font, baseline, label, HorizontalAlignment.Left, box.Size.X - (2 * TextInset), FontSize, active ? TextColor : IdleColor);
        var minesOut = PauseTexts.MinesOut(slot.Weapon, MineField.Out(_mines, index));
        if (minesOut.Length > 0)
        {
            var capped = Gunnery.IsCapped(slot, index, _mines);
            DrawString(font, baseline, minesOut, HorizontalAlignment.Right, box.Size.X - (2 * TextInset), FontSize, capped ? DryColor : active ? TextColor : IdleColor);
        }

        var loaded = (float)(1 - slot.ReloadFraction);
        var bar = new Rect2(box.Position.X, box.End.Y - ReloadBarHeight, box.Size.X * loaded, ReloadBarHeight);
        var color = slot.LockedOut ? DryColor : LoadedColor;
        DrawRect(bar, active ? color : color with { A = 0.4f });
    }
}
