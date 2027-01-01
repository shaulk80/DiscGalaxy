using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>The art data (<see cref="ArtCatalog"/>) as the drawing code uses it: the shared colors in the engine's type, each effect's look as it is.</summary>
public sealed record ArtLooks(ShotColors PlayerShot, ShotColors HostileShot, ShotColors MissileShot, Color Repair, MortarLook Mortar, MendLinkLook MendLink, HostileMineLook HostileMine, HostileBranchLook HostileBranch, CloakLook Cloak, TeleportLook Teleport, HullBarLook HullBar, ZoomLook Zoom, Color DebrisShade, PlanetLook Planet, StarLook Star)
{
    public static ArtLooks From(ArtCatalog art)
    {
        return new ArtLooks(Shot(art.Colors.PlayerShot), Shot(art.Colors.HostileShot), Shot(art.Colors.MissileShot), art.Colors.Repair.ToGodot(), art.Mortar, art.MendLink, art.HostileMine, art.HostileBranch, art.Cloak, art.Teleport, art.HullBar, art.Zoom, art.Debris.Shade.ToGodot(), art.Planet, art.Star);
    }

    private static ShotColors Shot(GlowColors colors)
    {
        return new ShotColors(colors.Glow.ToGodot(), colors.Core.ToGodot());
    }
}
