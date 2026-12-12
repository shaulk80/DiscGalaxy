using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The pointer to the exit portal on the HUD while it is out of view: a dart at the screen's edge on the line from the
/// middle toward it, in the portal's violet (dim while it is closed), with its countdown or "Portal open" beside it.
/// Hidden while the portal is in view, in the tactical pause and once the fight is decided.
/// </summary>
public partial class PortalPointer : Control
{
    private const float EdgeMargin = 24;

    private const float TextGap = 8;

    private const int TextSize = 14;

    private static readonly Color OpenColor = new(0.85f, 0.55f, 1f);

    private static readonly Color ClosedColor = new(0.55f, 0.42f, 0.7f);

    private Portal? _portal;

    /// <summary>True while the pointer is drawn; read by the portal check.</summary>
    public bool Pointing { get; private set; }

    /// <param name="active">False in the tactical pause and once the fight is decided.</param>
    public void Show(Portal? portal, bool active)
    {
        _portal = active ? portal : null;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Pointing = false;
        if (_portal is not { } portal)
        {
            return;
        }

        var screen = GetViewportRect();
        var toScreen = GetViewport().GetCanvasTransform();
        var center = toScreen * portal.Shape.Center.ToGodot();
        var field = screen.Grow(-EdgeMargin);
        var reach = (float)portal.Shape.Radius * toScreen.Scale.X;
        if (field.Grow(reach).HasPoint(center))
        {
            return;
        }

        var middle = screen.GetCenter();
        var toPortal = center - middle;
        var tip = Dart.EdgeTip(middle, field.Size / 2, toPortal);
        var along = toPortal.Normalized();
        var color = portal.IsOpen ? OpenColor : ClosedColor;
        Dart.Draw(this, tip, along, color);
        DrawLabel(ScreenTexts.PortalPointer(portal), tip, along, color);
        Pointing = true;
    }

    /// <summary>The text behind the dart's tail, toward the middle of the screen.</summary>
    private void DrawLabel(string text, Vector2 tip, Vector2 along, Color color)
    {
        var font = ThemeDB.FallbackFont;
        var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, TextSize);
        var reach = (Mathf.Abs(along.X) * size.X / 2) + (Mathf.Abs(along.Y) * size.Y / 2);
        var middle = tip - (along * (Dart.Size + TextGap + reach));
        var baseline = middle + new Vector2(-size.X / 2, font.GetAscent(TextSize) - (size.Y / 2));
        DrawString(font, baseline, text, HorizontalAlignment.Left, -1, TextSize, color);
    }
}
