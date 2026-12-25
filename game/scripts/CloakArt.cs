using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the flash of an enemy's outline as its cloak comes on or goes off (decision 0059); while the cloak is on,
/// <see cref="CloakLayer"/> draws it. The color, strength and width are in game/data/art/cloak.json (<see cref="CloakLook"/>).
/// </summary>
public static class CloakArt
{
    /// <param name="outline">The hull's corners, in the canvas's coordinates.</param>
    /// <param name="flash">From 1, just cloaked or uncloaked, to 0, over.</param>
    public static void DrawFlash(CanvasItem canvas, Vector2[] outline, float flash)
    {
        var look = ArtStore.Current.Cloak;
        canvas.DrawPolyline([.. outline, outline[0]], look.Color.ToGodot() with { A = (float)look.FlashStrength * flash }, (float)look.FlashWidth, true);
    }

    /// <summary>How bright the flash of an enemy's cloak is now: 1 at the change to 0 once a new cloak has settled, or a while after one went off.</summary>
    public static float Flash(Enemy enemy)
    {
        if (enemy.Kind.Cloak is not { } cloak || enemy.Cloak.SecondsSinceChange(cloak) is not { } age)
        {
            return 0;
        }

        var duration = enemy.IsCloaked ? cloak.Settle : ArtStore.Current.Cloak.FlashSeconds;
        return duration > 0 ? Mathf.Clamp(1 - (float)(age / duration), 0, 1) : 0;
    }
}
