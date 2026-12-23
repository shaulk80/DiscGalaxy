using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>Controls laid out in columns side by side, each filled from the top before the next one starts.</summary>
public partial class CellColumns : HBoxContainer
{
    /// <summary>Pixels between two columns.</summary>
    public const int ColumnSeparation = 24;

    /// <summary>Lays the cells out; call it once.</summary>
    /// <param name="maxRows">At most how many cells a column holds.</param>
    /// <param name="rowSeparation">Pixels between the cells of a column.</param>
    public void Fill(IEnumerable<Control> cells, int maxRows, int rowSeparation)
    {
        AddThemeConstantOverride("separation", ColumnSeparation);
        foreach (var chunk in cells.Chunk(maxRows))
        {
            var column = new VBoxContainer();
            column.AddThemeConstantOverride("separation", rowSeparation);
            AddChild(column);
            foreach (var cell in chunk)
            {
                column.AddChild(cell);
            }
        }
    }
}
