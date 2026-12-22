using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The middle of the result screen: the fight's time and kills, the seed of a random or custom fight, on a loss the killing blow, then the damage the ship
/// took by source (enemy kind and attack), the most first, with the shield's part and the hull's.
/// <see cref="Setup"/> comes before the panel enters the tree.
/// </summary>
public partial class ResultPanel : VBoxContainer
{
    /// <summary>The node name, so the shell flow check can find the panel.</summary>
    public const string NodeName = "ResultPanel";

    private const int SourceColumnWidth = 280;

    private const int AmountColumnWidth = 80;

    private readonly List<string> _lines = [];

    private FightReport? _report;

    private string? _seedLine;

    /// <summary>The report on show, or null before <see cref="Setup"/>; read by the shell flow check.</summary>
    public FightReport? Report => _report;

    /// <summary>The panel's texts, one per label, in order; read by the shell flow check.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <param name="seedLine">Names the seed of a fight with random starts (<see cref="ScreenTexts.Seed"/>); null for other fights.</param>
    public void Setup(FightReport report, string? seedLine = null)
    {
        _report = report;
        _seedLine = seedLine;
    }

    public override void _Ready()
    {
        Name = NodeName;
        AddThemeConstantOverride("separation", 12);
        if (_report is null)
        {
            GD.PushError("ResultPanel entered the tree without a report.");
            return;
        }

        AddChild(CreateLabel(ScreenTexts.FightSummary(_report), HorizontalAlignment.Center));
        if (_seedLine is not null)
        {
            AddChild(CreateLabel(_seedLine, HorizontalAlignment.Center));
        }

        if (_report.KillingBlow is { } blow)
        {
            AddChild(CreateLabel(ScreenTexts.KillingBlow(blow), HorizontalAlignment.Center));
        }

        if (_report.Damage.Count == 0)
        {
            AddChild(CreateLabel(ScreenTexts.NoDamage, HorizontalAlignment.Center));
            return;
        }

        AddChild(CreateDamageTable(_report.Damage));
    }

    private GridContainer CreateDamageTable(IReadOnlyList<DamageEntry> damage)
    {
        var grid = new GridContainer { Columns = 3, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        grid.AddThemeConstantOverride("h_separation", 16);
        AddRow(grid, ScreenTexts.DamageHeading, ScreenTexts.ShieldColumn, ScreenTexts.HullColumn);
        foreach (var entry in damage)
        {
            AddRow(grid, ScreenTexts.SourceName(entry.Source), ScreenTexts.DamageAmount(entry.Shield), ScreenTexts.DamageAmount(entry.Hull));
        }

        return grid;
    }

    private void AddRow(GridContainer grid, string source, string shield, string hull)
    {
        grid.AddChild(CreateLabel(source, HorizontalAlignment.Left, SourceColumnWidth));
        grid.AddChild(CreateLabel(shield, HorizontalAlignment.Right, AmountColumnWidth));
        grid.AddChild(CreateLabel(hull, HorizontalAlignment.Right, AmountColumnWidth));
    }

    private Label CreateLabel(string text, HorizontalAlignment alignment, int width = 0)
    {
        _lines.Add(text);
        return new Label { Text = text, HorizontalAlignment = alignment, CustomMinimumSize = new Vector2(width, 0) };
    }
}
