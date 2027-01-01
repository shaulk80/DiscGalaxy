using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The arena's legend at the top left (decision 0064): the lines that explain the arena and its keys, and the ship's
/// status line below them. Hidden at the start of every fight unless the player set it to show (decision 0065); F1 shows
/// and hides both. Until the first F1, a short reminder of that key shows for a while in the place of a hidden legend. The node stops with the scene tree (Arena.tscn), so in the
/// tactical pause, when the arena hides it, F1 does nothing and the reminder keeps its time.
/// </summary>
public partial class LegendView : Control
{
    private const Key ToggleKey = Key.F1;

    /// <summary>Seconds the reminder shows, its fading included.</summary>
    private const double PromptSeconds = 6;

    private const double PromptFadeSeconds = 1;

    /// <summary>Pixels from the top of the legend to the status line, below the four lines of keys.</summary>
    private const float StatusTop = 108;

    private Label? _keys;

    private Label? _status;

    private Label? _prompt;

    private double _promptLeft = PromptSeconds;

    /// <summary>True while the keys and the status line show; the choice holds for the fight.</summary>
    public bool Open { get; private set; }

    /// <summary>True while the reminder of the key shows; read by the fight HUD check.</summary>
    public bool Prompting => !Open && _promptLeft > 0;

    public override void _Ready()
    {
        _keys = AddLabel("Keys", ScreenTexts.ArenaLegend(driftToggles: false), 0);
        _status = AddLabel("Status", string.Empty, StatusTop);
        _prompt = AddLabel("Prompt", ScreenTexts.LegendPrompt, 0);
        ShowLabels();
    }

    /// <summary>Starts the fight's legend as the player set it, with the keys as they work; call it once the legend is in the tree.</summary>
    public void Start(PlayerSettings settings)
    {
        if (_keys is not null)
        {
            _keys.Text = ScreenTexts.ArenaLegend(settings.DriftToggle);
        }

        Open = settings.ShowLegend;
        _promptLeft = Open ? 0 : PromptSeconds;
        ShowLabels();
    }

    public override void _Process(double delta)
    {
        if (_promptLeft <= 0)
        {
            return;
        }

        _promptLeft -= delta;
        ShowLabels();
    }

    public override void _UnhandledKeyInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: ToggleKey })
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Open = !Open;
        _promptLeft = 0;
        ShowLabels();
    }

    /// <summary>The status line's text; it shows only while the legend is open.</summary>
    public void SetStatus(string text)
    {
        if (_status is not null)
        {
            _status.Text = text;
        }
    }

    private void ShowLabels()
    {
        if (_keys is null || _status is null || _prompt is null)
        {
            return;
        }

        _keys.Visible = Open;
        _status.Visible = Open;
        _prompt.Visible = Prompting;
        _prompt.Modulate = Colors.White with { A = (float)Mathf.Clamp(_promptLeft / PromptFadeSeconds, 0, 1) };
    }

    private Label AddLabel(string name, string text, float top)
    {
        var label = new Label { Name = name, Text = text, Position = new Vector2(0, top), MouseFilter = MouseFilterEnum.Ignore };
        HudShade.Outline(label);
        AddChild(label);
        return label;
    }
}
