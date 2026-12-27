using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>The nodes of the arena scene that the arena screen drives, found by their paths in Arena.tscn.</summary>
public sealed record ArenaNodes(
    ColorRect Background,
    BackdropLayer Backdrop,
    DustLayer Dust,
    ArenaField Field,
    CombatView Combat,
    CloakLayer Cloaks,
    FightNode Fight,
    ShipNode Ship,
    ShipCamera Camera,
    HullBarLayer HullBars,
    Label PortalStatus,
    LegendView Legend,
    HudBarView Energy,
    HudBarView Hull,
    WeaponsHudView Weapons,
    SignatureHudView Signature,
    ShieldHudView Shield,
    DriftHudView Drift,
    PauseOverlay Pause,
    GiveUpPrompt GiveUp,
    PortalPointer Portal,
    MissilePointers Missiles,
    TeleportPointers Teleports)
{
    public static Result<ArenaNodes> Find(Node root)
    {
        var missing = new List<string>();
        var nodes = new ArenaNodes(
            Get<ColorRect>(root, "Background/Fill", missing),
            Get<BackdropLayer>(root, "Backdrop", missing),
            Get<DustLayer>(root, "Dust", missing),
            Get<ArenaField>(root, "Field", missing),
            Get<CombatView>(root, "Combat", missing),
            Get<CloakLayer>(root, "Cloaks", missing),
            Get<FightNode>(root, "Fight", missing),
            Get<ShipNode>(root, "Ship", missing),
            Get<ShipCamera>(root, "Ship/Camera", missing),
            Get<HullBarLayer>(root, "HullBars", missing),
            Get<Label>(root, "Hud/PortalStatus", missing),
            Get<LegendView>(root, "Hud/Legend", missing),
            Get<HudBarView>(root, "Hud/Energy", missing),
            Get<HudBarView>(root, "Hud/Hull", missing),
            Get<WeaponsHudView>(root, "Hud/Weapons", missing),
            Get<SignatureHudView>(root, "Hud/Signature", missing),
            Get<ShieldHudView>(root, "Hud/Shield", missing),
            Get<DriftHudView>(root, "Hud/Drift", missing),
            Get<PauseOverlay>(root, "Hud/Pause", missing),
            Get<GiveUpPrompt>(root, "Hud/GiveUp", missing),
            Get<PortalPointer>(root, "Hud/Portal", missing),
            Get<MissilePointers>(root, "Hud/Missiles", missing),
            Get<TeleportPointers>(root, "Hud/Teleports", missing));
        if (missing.Count > 0)
        {
            return Result<ArenaNodes>.Fail($"Arena scene is missing nodes: {string.Join(", ", missing)}.");
        }

        return Result<ArenaNodes>.Ok(nodes);
    }

    private static T Get<T>(Node root, string path, List<string> missing)
        where T : Node
    {
        var node = root.GetNodeOrNull<T>(path);
        if (node is null)
        {
            missing.Add(path);
        }

        return node!;
    }
}
