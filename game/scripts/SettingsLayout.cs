using Godot;

namespace DiscGalaxy.Game;

/// <summary>The sizes the lines of the Settings screen share, so names and controls stand in columns.</summary>
public static class SettingsLayout
{
    public const int Separation = 16;

    public static readonly Vector2 NameSize = new(130, 0);

    public static readonly Vector2 SliderSize = new(320, 32);

    public static readonly Vector2 ValueSize = new(56, 0);

    /// <summary>The buttons of a choice reach from the sliders' left end to the values' right end.</summary>
    public static readonly Vector2 ChoiceSize = new(SliderSize.X + Separation + ValueSize.X, 0);
}
