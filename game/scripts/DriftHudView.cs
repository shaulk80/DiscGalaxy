using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The sign of drifting on the HUD (decision 0065), a box above the shield's: it shows only while flight assist is off,
/// so a drift left on as a toggle is not forgotten, and says how the key ends it. Its orange frame sets it apart from the
/// systems below, and it has no bar, since nothing runs out.
/// </summary>
public partial class DriftHudView : Control
{
    private static readonly Color FrameColor = new(1f, 0.45f, 0.1f);

    private bool _toggles;

    /// <param name="drifting">Flight assist is off.</param>
    /// <param name="toggles">The next press of the key ends the drift, rather than its release.</param>
    public void SetDrift(bool drifting, bool toggles)
    {
        Visible = drifting;
        if (toggles == _toggles)
        {
            return;
        }

        _toggles = toggles;
        QueueRedraw();
    }

    public override void _Draw()
    {
        new HudBox("Drift", ScreenTexts.DriftEnd(_toggles), true, 0, HudBox.ReadyColor) { FrameColor = FrameColor }.Draw(this);
    }
}
