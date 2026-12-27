using System;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>The gameplay options on the Settings screen (decision 0065), a <see cref="ChoiceRow"/> each; the next fight uses them.</summary>
public partial class GameplayRows : VBoxContainer
{
    /// <summary>The rows' node names, so the shell flow check can find them.</summary>
    public const string DriftRow = "DriftChoice";

    public const string HullBarsRow = "HullBarsChoice";

    public const string LegendRow = "LegendChoice";

    public const string CameraRow = "CameraChoice";

    private static readonly bool[] OffOn = [false, true];

    private static readonly bool[] OnOff = [true, false];

    private PlayerSettings _settings = PlayerSettings.Defaults;

    /// <summary>What the picked value changes in the settings, on every pick.</summary>
    public event Action<Func<PlayerSettings, PlayerSettings>>? Changed;

    /// <summary>Sets the values the rows start at; call it before the rows enter the tree.</summary>
    public void Setup(PlayerSettings settings)
    {
        _settings = settings;
    }

    public override void _Ready()
    {
        AddRow(DriftRow, SettingsTexts.DriftName, OffOn, SettingsTexts.DriftOption, _settings.DriftToggle, (settings, toggle) => settings with { DriftToggle = toggle });
        AddRow(HullBarsRow, SettingsTexts.HullBarsName, Enum.GetValues<HullBarChoice>(), SettingsTexts.HullBarsOption, _settings.HullBars, (settings, bars) => settings with { HullBars = bars });
        AddRow(LegendRow, SettingsTexts.LegendName, OffOn, SettingsTexts.LegendOption, _settings.ShowLegend, (settings, shown) => settings with { ShowLegend = shown });
        AddRow(CameraRow, SettingsTexts.CameraName, OnOff, SettingsTexts.CameraOption, _settings.CameraLead, (settings, leads) => settings with { CameraLead = leads });
    }

    /// <param name="values">What the row offers, from left to right.</param>
    /// <param name="change">Puts a value into the settings.</param>
    private void AddRow<T>(string nodeName, string title, T[] values, Func<T, string> text, T current, Func<PlayerSettings, T, PlayerSettings> change)
    {
        var row = new ChoiceRow { Name = nodeName };
        row.Setup(title, [.. values.Select(text)], Array.IndexOf(values, current));
        row.Picked += index => Changed?.Invoke(settings => change(settings, values[index]));
        AddChild(row);
    }
}
