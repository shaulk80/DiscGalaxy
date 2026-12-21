using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The hulls of the session screen, a card each in the order of hulls.json (<see cref="HullCard"/>), all icons at one
/// scale, together as wide as the screen's other rows; the picked hull's card is pressed. Pressing a card reports its hull's id. <see cref="Setup"/> comes before
/// the cards enter the tree.
/// </summary>
public partial class HullCards : HBoxContainer
{
    /// <summary>The node name, so the checks can find the cards.</summary>
    public const string NodeName = "HullCards";

    private const int CardSeparation = 16;

    private readonly ButtonGroup _picked = new();

    private readonly List<HullCard> _cards = [];

    private IReadOnlyList<ShipParameters> _hulls = [];

    private string? _hullId;

    /// <summary>The id of the hull whose card was pressed.</summary>
    public event Action<string>? HullPicked;

    /// <summary>The cards shown, in order; read by the loadout check.</summary>
    public IReadOnlyList<HullCard> Cards => _cards;

    /// <param name="hullId">The hull picked so far; its card starts pressed.</param>
    public void Setup(IReadOnlyList<ShipParameters> hulls, string hullId)
    {
        _hulls = hulls;
        _hullId = hullId;
    }

    public override void _Ready()
    {
        Name = NodeName;
        AddThemeConstantOverride("separation", CardSeparation);
        var reach = HullIcon.Reach(_hulls);
        foreach (var hull in _hulls)
        {
            var card = new HullCard { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            card.Setup(hull, reach, _picked);
            card.SetPressedNoSignal(hull.Id == _hullId);
            card.Pressed += () => HullPicked?.Invoke(hull.Id);
            _cards.Add(card);
            AddChild(card);
        }
    }

    /// <summary>Presses the hull's card as the player would; false, and nothing changes, for an id it has no card for.</summary>
    public bool Pick(string hullId)
    {
        var card = _cards.FirstOrDefault(card => card.Hull?.Id == hullId);
        if (card is null)
        {
            return false;
        }

        // Setting ButtonPressed lets go of the group's other card (SetPressedNoSignal would not); only a click emits Pressed.
        card.ButtonPressed = true;
        HullPicked?.Invoke(hullId);
        return true;
    }
}
