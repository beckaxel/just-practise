namespace JustPractise.Core.Workspace;

/// <summary>Ein Werkzeug als Kachel: so viele Spalten breit und Zeilen hoch.</summary>
public sealed record ToolTile(ToolKind Tool, int Columns, int Rows)
{
    /// <summary>
    /// Die kleinste Kachel, die das Werkzeug erlaubt: Der Player braucht für Wellenform und Knöpfe 4 × 3, Metronom
    /// und Stimmgerät brauchen 2 × 2, der Übetimer kommt mit einer Zeile aus (dann steht der Knopf neben dem Balken).
    /// </summary>
    public static ToolTile Minimum(ToolKind tool) => tool switch
    {
        ToolKind.Player => new(tool, 4, 3),
        ToolKind.Timer => new(tool, 2, 1),
        _ => new(tool, 2, 2),
    };

    /// <summary>Hält die Größe im Raster und über der Mindestgröße des Werkzeugs.</summary>
    public ToolTile Clamped()
    {
        var minimum = Minimum(Tool);
        var columns = Math.Clamp(Columns, minimum.Columns, WorkspaceLayout.Columns);
        var rows = Math.Max(Rows, minimum.Rows);
        return columns == Columns && rows == Rows ? this : this with { Columns = columns, Rows = rows };
    }
}
