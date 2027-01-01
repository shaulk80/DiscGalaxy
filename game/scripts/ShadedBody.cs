using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Something large and round of an arena that a shader draws around its center: the planet (<see cref="PlanetBody"/>) or the star
/// (<see cref="StarBody"/>), decision 0073. It lies under everything else of the arena field.
/// </summary>
public abstract partial class ShadedBody : Node2D
{
    private readonly ShaderMaterial _shading = new();

    /// <summary>The shader that draws it, a file of res://shaders.</summary>
    protected abstract string ShaderPath { get; }

    /// <summary>Pixels from its center to the farthest it draws.</summary>
    protected abstract float Reach { get; }

    public override void _Ready()
    {
        ShowBehindParent = true;
        _shading.Shader = GD.Load<Shader>(ShaderPath);
        Material = _shading;
    }

    /// <summary>Hands the values of its look and its size to the shader (<see cref="SetValue"/>), each time it is drawn.</summary>
    protected abstract void SetLook();

    protected void SetValue(string name, Variant value)
    {
        _shading.SetShaderParameter(name, value);
    }

    /// <summary>Hands on a color of the art data as the shader takes it.</summary>
    protected void SetColor(string name, Color color)
    {
        SetValue(name, new Vector3(color.R, color.G, color.B));
    }

    /// <summary>The square its shader fills.</summary>
    protected Rect2 Frame()
    {
        return new Rect2(-Vector2.One * Reach, Vector2.One * Reach * 2);
    }
}
